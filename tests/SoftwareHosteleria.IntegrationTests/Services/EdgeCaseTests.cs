using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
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
/// Batch 6.2: Edge Cases — Escenarios límite y condiciones de carrera.
/// Verifica concurrencia, mesas sin items, ciclos rápidos de apertura/cierre
/// y que el fallback Ghost→Legal no corrompe el Stream A.
/// </summary>
public class EdgeCaseTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private static readonly Guid TestTenantA = TestTenantContext.TestTenantA;

    public EdgeCaseTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ─── Helpers ────────────────────────────────────────────────

    /// <summary>
    /// Configura el TenantContext compartido para el tenant de test.
    /// </summary>
    private void SetupContext()
    {
        _factory.TenantContext.TenantId = TestTenantA;
        _factory.TenantContext.LicenseType = LicenseType.FULL;
        _factory.TenantContext.IsOperationalActive = true;
    }

    /// <summary>
    /// Configura LegalServiceMock para que devuelva un hash válido en el flujo legal.
    /// </summary>
    private void ConfigureLegalServiceForSuccess()
    {
        _factory.LegalServiceMock.GenerateTicketHashAsync(
            NSubstitute.Arg.Any<string?>(), NSubstitute.Arg.Any<string>(), NSubstitute.Arg.Any<long>(),
            NSubstitute.Arg.Any<decimal>(), NSubstitute.Arg.Any<string?>(), NSubstitute.Arg.Any<DateTime>()
        ).Returns("CURRENT_HASH");
    }

    /// <summary>
    /// Inserta un BusinessProfile para TestTenantA. Requerido por BillingService.
    /// </summary>
    private async Task<BusinessProfile> SeedBusinessProfileAsync(ApplicationDbContext db)
    {
        var profile = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TestTenantA,
            RazonSocial = "Edge Case S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Borde 1",
            CodigoPostal = "28001",
            Ciudad = "Madrid",
            Provincia = "Madrid",
            Pais = "España",
            SerieFactura = "F2026-",
            SerieFacturaSimplificada = "FS2026-",
            IvaPorDefecto = 10m
        };
        db.Set<BusinessProfile>().Add(profile);
        await db.SaveChangesAsync();
        return profile;
    }

    /// <summary>
    /// Crea un scope y devuelve DbContext + MesaService.
    /// </summary>
    private (ApplicationDbContext Db, MesaService MesaService) CreateScopedServices()
    {
        var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mesaService = scope.ServiceProvider.GetRequiredService<MesaService>();
        _factory.TenantContext.TenantId = TestTenantA;
        return (db, mesaService);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 9.1: ConcurrentFacturarMesa_SameMesa_OnlyOneTicket
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task ConcurrentFacturarMesa_SameMesa_OnlyOneTicket()
    {
        // Arrange
        SetupContext();
        ConfigureLegalServiceForSuccess();

        var (db, _) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 910,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Cerveza Concurrente",
            Cantidad = 1,
            PrecioUnitario = 5.00m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        var mesaId = mesa.Id;

        // Act: lanzar 2 llamadas paralelas con scopes independientes
        TicketDto? result1 = null;
        TicketDto? result2 = null;
        Exception? exception1 = null;
        Exception? exception2 = null;

        var task1 = Task.Run(async () =>
        {
            using var scope = _factory.Services.CreateScope();
            var ms = scope.ServiceProvider.GetRequiredService<MesaService>();
            return await ms.FacturarMesaAsync(new FacturarMesaRequest(
                mesaId, MetodoPago.Efectivo, 2, "normal", null));
        });

        var task2 = Task.Run(async () =>
        {
            using var scope = _factory.Services.CreateScope();
            var ms = scope.ServiceProvider.GetRequiredService<MesaService>();
            return await ms.FacturarMesaAsync(new FacturarMesaRequest(
                mesaId, MetodoPago.Efectivo, 2, "normal", null));
        });

        try { result1 = await task1; }
        catch (Exception ex) { exception1 = ex; }

        try { result2 = await task2; }
        catch (Exception ex) { exception2 = ex; }

        // Assert: al menos una llamada tuvo éxito
        (result1 != null || result2 != null).Should().BeTrue(
            "al menos una llamada concurrente debe completar la facturación exitosamente");

        // Assert: exactamente 0 o 1 ticket para esta mesa (nunca 2)
        var tickets = await db.Tickets
            .Where(t => t.MesaId == mesaId)
            .ToListAsync();

        tickets.Count.Should().BeLessThanOrEqualTo(1,
            "la facturación concurrente sobre la misma mesa no debe generar tickets duplicados");

        // Assert: la mesa queda Libre tras la facturación exitosa
        var mesaFinal = await db.Mesas.FirstAsync(m => m.Id == mesaId);
        mesaFinal.Estado.Should().Be(EstadoMesa.Libre);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 9.2: MesaWithZeroItems_GeneratesTicket
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task MesaWithZeroItems_GeneratesTicket()
    {
        // Arrange
        SetupContext();
        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 920,
            Estado = EstadoMesa.Ocupada,
            Comensales = 1,
            TenantId = TestTenantA
        };
        // Sin items — mesa vacía
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Efectivo, mesa.Comensales, "normal", null));

        // Assert: ticket generado con valores 0
        result.Should().NotBeNull();
        result!.Total.Should().Be(0m, "una mesa sin items debe facturar con total cero");
        result.BaseImponible.Should().Be(0m);

        // Assert: QR contiene "importe=0.00"
        result.CodigoQR.Should().Contain("importe=0.00",
            "el código QR VeriFactu debe reflejar el importe cero");

        // Assert: ticket existe en BD
        var ticket = await db.Tickets.FirstOrDefaultAsync(t => t.MesaId == mesa.Id);
        ticket.Should().NotBeNull();
        ticket!.Total.Should().Be(0m);
        ticket.BaseImponible.Should().Be(0m);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 9.6: RapidOpenCloseCycle_SameMesa
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task RapidOpenCloseCycle_SameMesa()
    {
        // Arrange
        SetupContext();

        var (db, mesaService) = CreateScopedServices();

        var mesaNumero = 960;
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = mesaNumero,
            Estado = EstadoMesa.Libre,
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: ciclo rápido Abrir → Cerrar → Liberar → Abrir
        var empleadoId = Guid.NewGuid();

        // 1. Abrir
        var abrir1 = await mesaService.AbrirAsync(new AbrirMesaRequest(
            mesaNumero, 3, "ciclo", empleadoId));
        abrir1.Estado.Should().Be(EstadoMesa.Ocupada);

        // 2. Cerrar (requiere Ocupada o PendienteCobro)
        var cerrar = await mesaService.CerrarAsync(mesa.Id);
        cerrar.Estado.Should().Be(EstadoMesa.Cerrada);

        // 3. Liberar
        await mesaService.LiberarAsync(mesa.Id);

        var mesaLiberada = await db.Mesas.FirstAsync(m => m.Id == mesa.Id);
        mesaLiberada.Estado.Should().Be(EstadoMesa.Libre);

        // 4. Abrir nuevamente
        var abrir2 = await mesaService.AbrirAsync(new AbrirMesaRequest(
            mesaNumero, 5, "reciclado", empleadoId));

        // Assert
        abrir2.Estado.Should().Be(EstadoMesa.Ocupada,
            "la mesa debe poder reabrirse tras un ciclo completo de cierre y liberación");

        var mesaFinal = await db.Mesas.FirstAsync(m => m.Id == mesa.Id);
        mesaFinal.Estado.Should().Be(EstadoMesa.Ocupada);
        mesaFinal.Comensales.Should().Be(5);
        mesaFinal.CodigoComando.Should().Be("reciclado");
    }

    // ──────────────────────────────────────────────────────────────
    // Test: DiagnosticFlow_DoesNotCorrupt_StreamALegalData
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task DiagnosticFlow_DoesNotCorrupt_StreamALegalData()
    {
        // Arrange: mesa con contexto especial (99/1234) pero PinGestor=null
        // → el flujo Ghost NO se activa → cae a Stream A legal
        SetupContext();
        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 990,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Copa Fantasma Fallback",
            Cantidad = 1,
            PrecioUnitario = 12.00m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: PinGestor=null → el Ghost flow NO se activa → Stream A legal
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesa.Id, MetodoPago.Tarjeta, mesa.Comensales, mesa.CodigoComando,
            PinGestor: null));

        // Assert: el ticket legal existe en BD con todos los campos fiscales
        result.Should().NotBeNull("el fallback Ghost→Legal debe generar un ticket real en Stream A");
        result!.Total.Should().Be(12.00m);
        result.HashVeriFactu.Should().NotBeNullOrEmpty();
        result.CodigoQR.Should().NotBeNullOrEmpty();
        result.NumeroCorrelativo.Should().BeGreaterThan(0);

        // Assert: mesa queda Libre tras la facturación legal
        var mesaFinal = await db.Mesas
            .Include(m => m.Items)
            .FirstAsync(m => m.Id == mesa.Id);
        mesaFinal.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty();

        // Assert: exactamente 1 ticket en BD para esta mesa
        var tickets = await db.Tickets
            .Where(t => t.MesaId == mesa.Id)
            .ToListAsync();
        tickets.Should().HaveCount(1);
        tickets[0].Total.Should().Be(12.00m);
        tickets[0].HashActual.Should().NotBeNullOrEmpty();
    }
}
