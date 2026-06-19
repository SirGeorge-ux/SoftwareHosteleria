using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.IntegrationTests.Fixtures;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

/// <summary>
/// Batch 2: Fiscal Core — BillingService integration + end-to-end tests.
/// Verifica facturación legal (Stream A), encadenamiento de hashes, numeración correlativa,
/// snapshot inmutable del BusinessProfile y propagación de fallos de cifrado.
/// </summary>
public class BillingServiceIntegrationTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private static readonly Guid TestTenantA = TestTenantContext.TestTenantA;

    public BillingServiceIntegrationTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Configura el mock de GenerateTicketHashAsync para que devuelva un hash válido.
    /// Debe llamarse al inicio de cada test que requiera el flujo legal exitoso,
    /// para sobrescribir cualquier configuración previa (ej: ThrowsAsync de Test 1).
    /// </summary>
    private void ConfigureLegalServiceForSuccess()
    {
        _factory.LegalServiceMock.GenerateTicketHashAsync(
            Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<long>(),
            Arg.Any<decimal>(), Arg.Any<string?>(), Arg.Any<DateTime>()
        ).Returns("CURRENT_HASH");
    }

    /// <summary>
    /// Inserta un BusinessProfile para el tenant de test en la base de datos.
    /// </summary>
    private async Task<BusinessProfile> SeedBusinessProfileAsync(ApplicationDbContext db)
    {
        var profile = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TestTenantA,
            RazonSocial = "Bar Test S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Mayor 1",
            CodigoPostal = "28001",
            Ciudad = "Madrid",
            Provincia = "Madrid",
            Pais = "España",
            SerieFactura = "F2026-",
            IvaPorDefecto = 10m
        };
        db.Set<BusinessProfile>().Add(profile);
        await db.SaveChangesAsync();
        return profile;
    }

    /// <summary>Crea un scope, configura el tenant y devuelve db + MesaService.</summary>
    private (ApplicationDbContext Db, MesaService MesaService) CreateScopedServices()
    {
        var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mesaService = scope.ServiceProvider.GetRequiredService<MesaService>();

        // El TenantContext del factory es shared singleton; lo seteamos aquí
        _factory.TenantContext.TenantId = TestTenantA;

        return (db, mesaService);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 2.9: GenerateInvoice_WhenEncryptionFails_ThrowsLoudly
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task GenerateInvoice_WhenEncryptionFails_ThrowsLoudly()
    {
        // Arrange: hacer que LegalService lance EncryptionServiceUnavailableException
        _factory.LegalServiceMock.GenerateTicketHashAsync(
            Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<long>(),
            Arg.Any<decimal>(), Arg.Any<string?>(), Arg.Any<DateTime>()
        ).ThrowsAsync(new EncryptionServiceUnavailableException("Encryption service down"));

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 100,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Cerveza",
            Cantidad = 1,
            PrecioUnitario = 3.50m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        var ticketsBefore = await db.Tickets.CountAsync();

        // Act
        var act = () => mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Tarjeta, mesa.Comensales, "normal", null));

        // Assert: la excepción DEBE propagarse fuerte
        await act.Should().ThrowAsync<Exception>();

        // Assert: NINGÚN ticket fue persistido (la excepción ocurre ANTES del AddAsync)
        var ticketsAfter = await db.Tickets.CountAsync();
        ticketsAfter.Should().Be(ticketsBefore,
            "ningún ticket debe persistirse cuando el cifrado falla a mitad del flujo");
    }

    // ──────────────────────────────────────────────────────────────
    // Test 9.7: Invoice_AfterGhostFailed_GeneratesCorrectNumbering
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task Invoice_AfterGhostFailed_GeneratesCorrectNumbering()
    {
        // Arrange: mock de LegalService exitoso (sobrescribe cualquier throw previo)
        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        // Mesa con contexto especial (comensales=99, código="1234") que activa el check Ghost
        // pero con PinGestor INCORRECTO → cae a Stream A (facturación legal)
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 200,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Copa Especial",
            Cantidad = 1,
            PrecioUnitario = 8.00m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: PinGestor incorrecto → falla validación → cae a Stream A legal
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Tarjeta, mesa.Comensales, mesa.CodigoComando,
            PinGestor: "WRONG_PIN"));

        // Assert: se generó ticket real por Stream A
        result.Should().NotBeNull("el flujo Ghost falló y debe caer en facturación legal");
        result!.NumeroCorrelativo.Should().Be(1,
            "es el primer ticket emitido para este tenant en esta sesión de test");

        // Assert: mesa quedó Libre tras facturación exitosa
        var mesaFinal = await db.Mesas.FirstOrDefaultAsync(m => m.Id == mesa.Id);
        mesaFinal.Should().NotBeNull();
        mesaFinal!.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty();
    }

    // ──────────────────────────────────────────────────────────────
    // Test 10.1: HappyPath_LegalBilling_EndToEnd
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task HappyPath_LegalBilling_EndToEnd()
    {
        // Arrange
        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 300,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            TenantId = TestTenantA
        };
        // 10 € + 15 € = 25 € total
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Tapa Tortilla",
            Cantidad = 1,
            PrecioUnitario = 10m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Caña Damm",
            Cantidad = 1,
            PrecioUnitario = 15m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Tarjeta, mesa.Comensales, "normal", null));

        // Assert: DTO de respuesta con datos fiscales completos
        result.Should().NotBeNull();
        result!.HashVeriFactu.Should().NotBeNullOrEmpty();
        result.CodigoQR.Should().NotBeNullOrEmpty();
        result.NumeroCorrelativo.Should().BeGreaterThan(0);
        result.Total.Should().Be(25m);

        // Assert: mesa liberada en BD
        var mesaFinal = await db.Mesas
            .Include(m => m.Items)
            .FirstOrDefaultAsync(m => m.Id == mesa.Id);
        mesaFinal.Should().NotBeNull();
        mesaFinal!.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty();

        // Assert: exactamente 1 ticket persistido con la MesaId correcta
        var tickets = await db.Tickets
            .Where(t => t.MesaId == mesa.Id)
            .ToListAsync();
        tickets.Should().HaveCount(1);
        tickets[0].Total.Should().Be(25m);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 2.6: BusinessProfile_ChangesDontAffectExistingTickets
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task BusinessProfile_ChangesDontAffectExistingTickets()
    {
        // Arrange
        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();

        // Seed con RazonSocial específica
        var profile = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TestTenantA,
            RazonSocial = "Original S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Mayor 1",
            CodigoPostal = "28001",
            Ciudad = "Madrid",
            Provincia = "Madrid",
            Pais = "España",
            SerieFactura = "F2026-",
            IvaPorDefecto = 10m
        };
        db.Set<BusinessProfile>().Add(profile);
        await db.SaveChangesAsync();

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 400,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Café",
            Cantidad = 1,
            PrecioUnitario = 1.50m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: facturar — el ticket estampa el BusinessProfile vigente en este momento
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Efectivo, mesa.Comensales, "normal", null));
        result.Should().NotBeNull();

        // Modificar el BusinessProfile DESPUÉS de la facturación
        var modifiedProfile = await db.Set<BusinessProfile>()
            .FirstAsync(p => p.Id == profile.Id);
        modifiedProfile.RazonSocial = "Modified S.L.";
        await db.SaveChangesAsync();

        // Assert: el ticket conserva el snapshot del momento de emisión
        var ticket = await db.Tickets
            .FirstAsync(t => t.MesaId == mesa.Id);
        ticket.RazonSocialEmisor.Should().Be("Original S.L.",
            "el ticket debe conservar el snapshot fiscal del momento de emisión, " +
            "no el valor actual del BusinessProfile");
    }
}
