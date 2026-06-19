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
/// Batch 6.1: Licensing — IsOperationalActive checks en MesaService.
/// Verifica que los endpoints core (AbrirAsync y FacturarMesaAsync) respetan
/// las restricciones de licencia antes de cualquier operación de negocio.
/// </summary>
public class LicensingTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private static readonly Guid TestTenantA = TestTenantContext.TestTenantA;

    public LicensingTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ─── Helpers ────────────────────────────────────────────────

    /// <summary>
    /// Restaura el TenantContext compartido a sus valores por defecto.
    /// Obligatorio al inicio de cada test porque el singleton persiste entre tests.
    /// </summary>
    private void ResetTenantContext()
    {
        _factory.TenantContext.TenantId = TestTenantA;
        _factory.TenantContext.LicenseType = LicenseType.FULL;
        _factory.TenantContext.IsOperationalActive = true;
    }

    /// <summary>
    /// Configura el mock de LegalService para el flujo legal exitoso.
    /// Necesario para tests que requieran facturación (Stream A).
    /// </summary>
    private void ConfigureLegalServiceForSuccess()
    {
        _factory.LegalServiceMock.GenerateTicketHashAsync(
            NSubstitute.Arg.Any<string?>(), NSubstitute.Arg.Any<string>(), NSubstitute.Arg.Any<long>(),
            NSubstitute.Arg.Any<decimal>(), NSubstitute.Arg.Any<string?>(), NSubstitute.Arg.Any<DateTime>()
        ).Returns("CURRENT_HASH");
    }

    /// <summary>
    /// Inserta un BusinessProfile para TestTenantA. Requerido por BillingService
    /// para tests que involucren facturación legal.
    /// </summary>
    private async Task<BusinessProfile> SeedBusinessProfileAsync(ApplicationDbContext db)
    {
        var profile = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TestTenantA,
            RazonSocial = "Licensing Test S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Licencia 1",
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
    /// Crea un scope fresco y devuelve DbContext + MesaService.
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
    // Test 6.1: PUB_BlocksDaytime_ThrowsLicenseRestriction
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task PUB_BlocksDaytime_ThrowsLicenseRestriction()
    {
        // Arrange
        ResetTenantContext();
        _factory.TenantContext.LicenseType = LicenseType.PUB;
        _factory.TenantContext.IsOperationalActive = false;

        var (_, mesaService) = CreateScopedServices();

        var request = new AbrirMesaRequest(1, 2, "normal", Guid.NewGuid());

        // Act
        var act = () => mesaService.AbrirAsync(request);

        // Assert: el bloqueo por licencia ocurre ANTES de cualquier acceso a DB
        await act.Should().ThrowAsync<LicenseRestrictionException>();
    }

    // ──────────────────────────────────────────────────────────────
    // Test 6.2: PUB_AllowsNightime_OpensSuccessfully
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task PUB_AllowsNightime_OpensSuccessfully()
    {
        // Arrange
        ResetTenantContext();
        _factory.TenantContext.LicenseType = LicenseType.PUB;
        _factory.TenantContext.IsOperationalActive = true;

        var (db, mesaService) = CreateScopedServices();

        var mesaNumero = 610;
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = mesaNumero,
            Estado = EstadoMesa.Libre,
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        var request = new AbrirMesaRequest(mesaNumero, 2, "normal", Guid.NewGuid());

        // Act
        var result = await mesaService.AbrirAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Estado.Should().Be(EstadoMesa.Ocupada);

        var mesaFinal = await db.Mesas.FirstAsync(m => m.Id == mesa.Id);
        mesaFinal.Estado.Should().Be(EstadoMesa.Ocupada);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 6.3: RESTAURANT_BlocksNightime
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task RESTAURANT_BlocksNightime()
    {
        // Arrange
        ResetTenantContext();
        _factory.TenantContext.LicenseType = LicenseType.RESTAURANT;
        _factory.TenantContext.IsOperationalActive = false;

        var (_, mesaService) = CreateScopedServices();

        var request = new AbrirMesaRequest(1, 2, "normal", Guid.NewGuid());

        // Act
        var act = () => mesaService.AbrirAsync(request);

        // Assert
        await act.Should().ThrowAsync<LicenseRestrictionException>();
    }

    // ──────────────────────────────────────────────────────────────
    // Test 6.4: RESTAURANT_AllowsDaytime
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task RESTAURANT_AllowsDaytime()
    {
        // Arrange
        ResetTenantContext();
        _factory.TenantContext.LicenseType = LicenseType.RESTAURANT;
        _factory.TenantContext.IsOperationalActive = true;

        var (db, mesaService) = CreateScopedServices();

        var mesaNumero = 640;
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = mesaNumero,
            Estado = EstadoMesa.Libre,
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        var request = new AbrirMesaRequest(mesaNumero, 3, "normal", Guid.NewGuid());

        // Act
        var result = await mesaService.AbrirAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Estado.Should().Be(EstadoMesa.Ocupada);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 6.5: FULL_AllowsAllFranjas
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task FULL_AllowsAllFranjas()
    {
        // Arrange
        ResetTenantContext();
        _factory.TenantContext.LicenseType = LicenseType.FULL;
        _factory.TenantContext.IsOperationalActive = true;

        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesaNumero = 650;
        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = mesaNumero,
            Estado = EstadoMesa.Libre,
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act 1: Abrir la mesa
        var abrirRequest = new AbrirMesaRequest(mesaNumero, 4, "full", Guid.NewGuid());
        var abrirResult = await mesaService.AbrirAsync(abrirRequest);

        // Assert 1
        abrirResult.Estado.Should().Be(EstadoMesa.Ocupada);

        // Act 2: Añadir items y facturar
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Cerveza Full",
            Cantidad = 2,
            PrecioUnitario = 4.50m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        await db.SaveChangesAsync();

        var facturarRequest = new FacturarMesaRequest(
            mesa.Id, MetodoPago.Tarjeta, mesa.Comensales, "full", null);
        var facturarResult = await mesaService.FacturarMesaAsync(facturarRequest);

        // Assert 2: ambas operaciones exitosas
        facturarResult.Should().NotBeNull();
        facturarResult!.Total.Should().Be(9.00m);

        var mesaFinal = await db.Mesas.FirstAsync(m => m.Id == mesa.Id);
        mesaFinal.Estado.Should().Be(EstadoMesa.Libre);
    }

    // ──────────────────────────────────────────────────────────────
    // Test 6.8: FacturarMesaAsync_AlsoChecks_IsOperationalActive
    // ──────────────────────────────────────────────────────────────
    [Fact]
    public async Task FacturarMesaAsync_AlsoChecks_IsOperationalActive()
    {
        // Arrange: preparar datos reales pero BLOQUEAR la operación
        ResetTenantContext();
        _factory.TenantContext.IsOperationalActive = true; // temporal: necesitamos crear datos

        ConfigureLegalServiceForSuccess();

        var (db, mesaService) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var mesa = new Mesa
        {
            Id = Guid.NewGuid(),
            Numero = 680,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Café con leche",
            Cantidad = 1,
            PrecioUnitario = 2.50m,
            MesaId = mesa.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // AHORA bloqueamos la operación
        _factory.TenantContext.IsOperationalActive = false;

        var request = new FacturarMesaRequest(
            mesa.Id, MetodoPago.Efectivo, mesa.Comensales, "normal", null);

        // Act
        var act = () => mesaService.FacturarMesaAsync(request);

        // Assert: bloqueo ANTES de cualquier facturación
        await act.Should().ThrowAsync<LicenseRestrictionException>();

        // Verificar que NO se generó ningún ticket (el bloqueo es previo a billing)
        var tickets = await db.Tickets.Where(t => t.MesaId == mesa.Id).ToListAsync();
        tickets.Should().BeEmpty("ningún ticket debe persistirse cuando IsOperationalActive es false");
    }
}
