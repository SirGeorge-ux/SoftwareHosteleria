using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.IntegrationTests.Fixtures;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

/// <summary>
/// Batch 4: Stream B Diagnostic Flow — Tests de integración.
/// Valida el flujo completo de activación, cifrado, persistencia en MongoDB,
/// limpieza de Redis, emisión de métricas y manejo de fallos parciales.
/// Usa SystemDiagnosticService directamente para bypass del chequeo de PIN
/// (IEmpleadoRepository no está mockeado en el factory).
/// </summary>
public class DiagnosticFlowTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private static readonly Guid TestTenantA = TestTenantContext.TestTenantA;

    public DiagnosticFlowTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ─── Helpers ────────────────────────────────────────────────

    /// <summary>
    /// Configura DiagnosticCacheMock.GetAsync para devolver DiagnosticData válido.
    /// Requerido para que FinalizeDiagnosticPaymentAsync pase la comprobación de nulidad.
    /// </summary>
    private void ConfigureDiagnosticForSuccess()
    {
        _factory.DiagnosticCacheMock
            .GetAsync<SystemDiagnosticService.DiagnosticData>(Arg.Any<string>())
            .Returns(new SystemDiagnosticService.DiagnosticData(
                Guid.NewGuid(), 1, new List<object> { new { Name = "Test" } }, 25m, DateTime.UtcNow));
    }

    /// <summary>
    /// Restaura LegalServiceMock.GenerateTicketHashAsync al valor por defecto del factory.
    /// Requerido para tests de Stream A tras cualquier test que haya alterado el mock.
    /// </summary>
    private void ConfigureLegalServiceForSuccess()
    {
        _factory.LegalServiceMock.GenerateTicketHashAsync(
            Arg.Any<string?>(), Arg.Any<string>(), Arg.Any<long>(),
            Arg.Any<decimal>(), Arg.Any<string?>(), Arg.Any<DateTime>()
        ).Returns("CURRENT_HASH");
    }

    /// <summary>
    /// Inserta un BusinessProfile para TestTenantA. Requerido por BillingService
    /// para tests que comprueban el fallback a Stream A.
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
            SerieFacturaSimplificada = "FS2026-",
            IvaPorDefecto = 10m
        };
        db.Set<BusinessProfile>().Add(profile);
        await db.SaveChangesAsync();
        return profile;
    }

    /// <summary>
    /// Crea un scope y devuelve DbContext + MesaService + SystemDiagnosticService.
    /// </summary>
    private (ApplicationDbContext Db, MesaService MesaService, SystemDiagnosticService DiagnosticService)
        CreateScopedServices()
    {
        var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var mesaService = scope.ServiceProvider.GetRequiredService<MesaService>();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        _factory.TenantContext.TenantId = TestTenantA;

        return (db, mesaService, diagnosticService);
    }

    /// <summary>
    /// Limpia el historial de llamadas de todos los mocks compartidos
    /// para evitar contaminación entre tests.
    /// </summary>
    private void ResetMockCallHistory()
    {
        _factory.DiagnosticCacheMock.ClearReceivedCalls();
        _factory.MongoStorageMock.ClearReceivedCalls();
        _factory.EncryptionServiceMock.ClearReceivedCalls();
        _factory.LegalServiceMock.ClearReceivedCalls();
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 1: ValidActivation_ThreeFactors_EntersDiagnosticMode (3.1)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task ValidActivation_ThreeFactors_EntersDiagnosticMode()
    {
        ResetMockCallHistory();

        // Arrange: crear mesa con los valores trigger
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 101,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: activar modo diagnóstico directamente (bypass del PIN)
        await diagnosticService.ActivateDiagnosticModeAsync(mesaId, 99, "1234");

        // Assert: Redis SetAsync llamado con clave diag:mesa:{id}
        await _factory.DiagnosticCacheMock.Received(1)
            .SetAsync<object>(
                Arg.Is<string>(s => s.StartsWith("diag:mesa:")),
                Arg.Any<object>(),
                Arg.Any<TimeSpan?>());

        // Assert: métrica EVT:7A emitida
        await _factory.DiagnosticCacheMock.Received(1)
            .PushMetricAsync(
                Arg.Any<string>(),
                Arg.Is<string>(s => s.Contains("EVT:7A")));
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 2: RejectedActivation_WrongComensales_FallsToStreamA (3.2)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task RejectedActivation_WrongComensales_FallsToStreamA()
    {
        ResetMockCallHistory();
        ConfigureLegalServiceForSuccess();

        var (db, mesaService, _) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        // Crear producto para los items
        var product = new Producto
        {
            Nombre = $"Café Test {Guid.NewGuid()}",
            Precio = 2.50m,
            TenantId = TestTenantA,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        // Mesa con comensales=2 (NO es 99) y código correcto
        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 201,
            Estado = EstadoMesa.Ocupada,
            Comensales = 2,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = product.Nombre,
            Cantidad = 1,
            PrecioUnitario = product.Precio,
            MesaId = mesaId,
            ProductoId = product.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: facturar con PinGestor (no importa, ValidateSpecialContext falla por comensales)
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesaId, MetodoPago.Tarjeta, mesa.Comensales, mesa.CodigoComando,
            PinGestor: "ANY_PIN"));

        // Assert: DiagnosticCache.SetAsync NUNCA fue llamado
        await _factory.DiagnosticCacheMock.DidNotReceive()
            .SetAsync<object>(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<TimeSpan?>());

        // Assert: Stream A facturó — devuelve TicketDto no nulo
        result.Should().NotBeNull("debe caer en Stream A y generar un ticket legal");

        // Assert: ticket existe en BD
        var ticketInDb = await db.Tickets.FirstOrDefaultAsync(t => t.MesaId == mesaId);
        ticketInDb.Should().NotBeNull("Stream A debe persistir el ticket en BD");
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 3: RejectedActivation_WrongCode_FallsToStreamA (3.3)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task RejectedActivation_WrongCode_FallsToStreamA()
    {
        ResetMockCallHistory();
        ConfigureLegalServiceForSuccess();

        var (db, mesaService, _) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var product = new Producto
        {
            Nombre = $"Té Test {Guid.NewGuid()}",
            Precio = 2.00m,
            TenantId = TestTenantA,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        // Mesa con comensales=99 y código INCORRECTO
        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 301,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "wrong",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = product.Nombre,
            Cantidad = 1,
            PrecioUnitario = product.Precio,
            MesaId = mesaId,
            ProductoId = product.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesaId, MetodoPago.Tarjeta, mesa.Comensales, mesa.CodigoComando,
            PinGestor: "ANY_PIN"));

        // Assert: DiagnosticCache.SetAsync NUNCA fue llamado
        await _factory.DiagnosticCacheMock.DidNotReceive()
            .SetAsync<object>(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<TimeSpan?>());

        // Assert: Stream A generó ticket
        result.Should().NotBeNull("debe caer en Stream A cuando el código no coincide");
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 4: RejectedActivation_NoPinGestor_FallsToStreamA (3.4)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task RejectedActivation_NoPinGestor_FallsToStreamA()
    {
        ResetMockCallHistory();
        ConfigureLegalServiceForSuccess();

        var (db, mesaService, _) = CreateScopedServices();
        await SeedBusinessProfileAsync(db);

        var product = new Producto
        {
            Nombre = $"Copa Test {Guid.NewGuid()}",
            Precio = 8.00m,
            TenantId = TestTenantA,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        // Mesa con condiciones trigger correctas (99, "1234")
        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 401,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = product.Nombre,
            Cantidad = 2,
            PrecioUnitario = product.Precio,
            MesaId = mesaId,
            ProductoId = product.Id,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Act: PinGestor = null → no entra en el if de validación de PIN
        var result = await mesaService.FacturarMesaAsync(new FacturarMesaRequest(
            mesaId, MetodoPago.Tarjeta, mesa.Comensales, mesa.CodigoComando,
            PinGestor: null));

        // Assert: DiagnosticCache.SetAsync NUNCA fue llamado
        await _factory.DiagnosticCacheMock.DidNotReceive()
            .SetAsync<object>(Arg.Any<string>(), Arg.Any<object>(), Arg.Any<TimeSpan?>());

        // Assert: Stream A generó ticket legal
        result.Should().NotBeNull("debe caer en Stream A cuando no hay PIN de gestor");
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 5: FullDiagnosticFlow_EncryptToMongoDB_CleansUp (3.5)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task FullDiagnosticFlow_EncryptToMongoDB_CleansUp()
    {
        ResetMockCallHistory();
        ConfigureDiagnosticForSuccess();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        // Crear mesa con items en BD
        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 501,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Menú Diagnóstico",
            Cantidad = 3,
            PrecioUnitario = 15.00m,
            MesaId = mesaId,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Activar modo diagnóstico (esto llama SetAsync + PushMetric en el mock)
        await diagnosticService.ActivateDiagnosticModeAsync(mesaId, 99, "1234");

        // Limpiar historial de llamadas para tener asserts limpios tras activación
        _factory.MongoStorageMock.ClearReceivedCalls();
        _factory.DiagnosticCacheMock.ClearReceivedCalls();

        // Act: finalizar pago diagnóstico
        await diagnosticService.FinalizeDiagnosticPaymentAsync(mesaId);

        // Assert: MongoDB recibió una escritura cifrada
        await _factory.MongoStorageMock.Received(1)
            .SaveEncryptedTicketAsync(
                Arg.Any<string>(),
                Arg.Any<object>());

        // Assert: Redis fue limpiado (RemoveAsync con clave diag:mesa:)
        await _factory.DiagnosticCacheMock.Received(1)
            .RemoveAsync(Arg.Is<string>(s => s.Contains("diag:mesa:")));

        // Assert: mesa quedó Libre en BD
        var mesaFinal = await db.Mesas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == mesaId);
        mesaFinal.Should().NotBeNull();
        mesaFinal!.Estado.Should().Be(EstadoMesa.Libre,
            "Stream B debe liberar la mesa tras finalizar el pago diagnóstico");
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 6: DiagnosticFlow_MongoDBFails_RedisNotCleaned (3.7)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task DiagnosticFlow_MongoDBFails_RedisNotCleaned()
    {
        ResetMockCallHistory();
        ConfigureDiagnosticForSuccess();

        // Hacer que MongoDB falle estrepitosamente
        _factory.MongoStorageMock
            .SaveEncryptedTicketAsync(Arg.Any<string>(), Arg.Any<object>())
            .ThrowsAsync(new Exception("MongoDB down"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 601,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        mesa.Items.Add(new PedidoItem
        {
            Id = Guid.NewGuid(),
            NombreProducto = "Item Fantasma",
            Cantidad = 1,
            PrecioUnitario = 50.00m,
            MesaId = mesaId,
            TenantId = TestTenantA
        });
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Activar modo diagnóstico (esto sí debería funcionar)
        await diagnosticService.ActivateDiagnosticModeAsync(mesaId, 99, "1234");

        // Act & Assert: la finalización DEBE lanzar porque MongoDB falla
        var act = () => diagnosticService.FinalizeDiagnosticPaymentAsync(mesaId);
        await act.Should().ThrowAsync<Exception>("MongoDB falla y la excepción debe propagarse");

        // Assert: Redis NO fue limpiado (la limpieza ocurre DESPUÉS de MongoDB)
        await _factory.DiagnosticCacheMock.DidNotReceive()
            .RemoveAsync(Arg.Any<string>());

        // Assert: mesa sigue Ocupada (Liberar nunca se ejecutó)
        var mesaFinal = await db.Mesas
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == mesaId);
        mesaFinal.Should().NotBeNull();
        mesaFinal!.Estado.Should().Be(EstadoMesa.Ocupada,
            "si MongoDB falla, el cleanup (Liberar) nunca se ejecuta");

        // Restaurar mock de MongoDB para no contaminar tests siguientes
        _factory.MongoStorageMock
            .SaveEncryptedTicketAsync(Arg.Any<string>(), Arg.Any<object>())
            .Returns(Task.CompletedTask);
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 7: DiagnosticFlow_EmitsMetrics_OnActivationAndFinalization (3.12)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task DiagnosticFlow_EmitsMetrics_OnActivationAndFinalization()
    {
        ResetMockCallHistory();
        ConfigureDiagnosticForSuccess();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 701,
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantA
        };
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Fase 1: Activar modo diagnóstico
        await diagnosticService.ActivateDiagnosticModeAsync(mesaId, 99, "1234");

        // Assert: métrica EVT:7A emitida
        await _factory.DiagnosticCacheMock.Received(1)
            .PushMetricAsync(
                Arg.Any<string>(),
                Arg.Is<string>(s => s.Contains("EVT:7A")));

        // Fase 2: Finalizar pago diagnóstico
        await diagnosticService.FinalizeDiagnosticPaymentAsync(mesaId);

        // Assert: métrica EVT:7F emitida
        await _factory.DiagnosticCacheMock.Received(1)
            .PushMetricAsync(
                Arg.Any<string>(),
                Arg.Is<string>(s => s.Contains("EVT:7F")));

        // Assert: total de llamadas PushMetricAsync = 2
        await _factory.DiagnosticCacheMock.Received(2)
            .PushMetricAsync(Arg.Any<string>(), Arg.Any<string>());
    }

    // ═══════════════════════════════════════════════════════════════
    // Test 8: DiagnosticFlow_NullData_ReturnsSilently (edge)
    // ═══════════════════════════════════════════════════════════════
    [Fact]
    public async Task DiagnosticFlow_NullData_ReturnsSilently()
    {
        ResetMockCallHistory();
        // NO configurar GetAsync → devuelve null por defecto

        using var scope = _factory.Services.CreateScope();
        var diagnosticService = scope.ServiceProvider.GetRequiredService<SystemDiagnosticService>();

        var nonExistentMesaId = Guid.NewGuid();

        // Act: finalizar con un ID de mesa que no tiene datos en Redis
        var act = () => diagnosticService.FinalizeDiagnosticPaymentAsync(nonExistentMesaId);

        // Assert: no lanza excepción — retorna silenciosamente
        await act.Should().NotThrowAsync(
            "cuando no hay datos en Redis, el método debe retornar sin hacer nada");

        // Assert: MongoDB NUNCA fue llamado
        await _factory.MongoStorageMock.DidNotReceive()
            .SaveEncryptedTicketAsync(Arg.Any<string>(), Arg.Any<object>());

        // Assert: Redis RemoveAsync NUNCA fue llamado
        await _factory.DiagnosticCacheMock.DidNotReceive()
            .RemoveAsync(Arg.Any<string>());
    }
}
