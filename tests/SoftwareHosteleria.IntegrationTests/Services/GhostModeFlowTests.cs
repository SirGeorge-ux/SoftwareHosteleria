using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
<<<<<<< HEAD
using SoftwareHosteleria.IntegrationTests.Fixtures;
=======
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Tenant;
>>>>>>> staging
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

/// <summary>
/// Tests de flujo completo del Modo Fantasma (Rule III/V).
/// Valida que tras una operación Ghost:
///   - Los datos se cifran y persisten en MongoDB (mock).
///   - Redis se limpia inmediatamente.
///   - SQLite no conserva ningún rastro (items borrados, mesa liberada).
/// </summary>
public class GhostModeFlowTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;

    public GhostModeFlowTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task FinalizeGhostPayment_DebeAnonimizarYBorrarRastroPorCompleto()
    {
        // 1. Arrange: Preparar una mesa con items en la BD In-Memory
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoftwareHosteleria.Infrastructure.Persistence.ApplicationDbContext>();
        var ghostService = scope.ServiceProvider.GetRequiredService<GhostModeService>();

        var tenantContext = scope.ServiceProvider.GetRequiredService<ITenantContext>() as TenantContext;
        var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        tenantContext!.TenantId = tenantId;

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = new Random().Next(1000, 9999),
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
<<<<<<< HEAD
            TenantId = TestTenantContext.TestTenantA
=======
            TenantId = tenantId,
>>>>>>> staging
        };

        var productName = $"Copa Balon {Guid.NewGuid()}";
        var product = new Producto
        {
            Nombre = productName,
            Precio = 12.50m,
            TenantId = TestTenantContext.TestTenantA,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        mesa.Items.Add(new PedidoItem
        {
            NombreProducto = productName,
            Cantidad = 2,
            PrecioUnitario = 12.50m,
            TenantId = TestTenantContext.TestTenantA,
            ProductoId = product.Id
        });

        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Simular que Redis tiene los datos del ticket volátil (Rule III)
        _factory.GhostStorageMock.GetAsync<GhostModeService.GhostData>(Arg.Any<string>())
            .Returns(new GhostModeService.GhostData(
                mesaId, mesa.Numero, new List<object>(), 25.0m, DateTime.UtcNow));

        _factory.EncryptionServiceMock.EncryptAsync(Arg.Any<string>())
            .Returns("ENCRYPTED_DATA_RESULT");

        // 2. Act: Finalizar el pago fantasma
        await ghostService.FinalizeGhostPaymentAsync(mesaId);

        // 3. Assert: LA PRUEBA DE FUEGO (REGLA III)

        // A. Se guardó cifrado en MongoDB (Rule V)
        await _factory.MongoStorageMock.Received(1)
            .SaveEncryptedTicketAsync(
                Arg.Is<string>(t => t == TestTenantContext.TestTenantA.ToString()),
                Arg.Any<object>());

        // B. Se borró de Redis inmediatamente (Rule III - Persistencia volátil)
        await _factory.GhostStorageMock.Received(1)
            .RemoveAsync($"ghost:mesa:{mesaId}");

        // C. Se borró de SQLite por completo (No deja rastro legal)
        var mesaFinal = await db.Mesas
            .Include(m => m.Items)
            .FirstOrDefaultAsync(m => m.Id == mesaId);

        mesaFinal.Should().NotBeNull();
<<<<<<< HEAD
        mesaFinal!.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty(
            "Porque el Modo Fantasma no deja rastro de los items en SQL según la Regla III.");
=======
        mesaFinal.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty("Porque el Modo Fantasma no deja rastro de los items en SQL según la Regla III.");
>>>>>>> staging
        mesaFinal.Comensales.Should().Be(0);
        mesaFinal.CodigoComando.Should().BeNull();
        mesaFinal.HoraApertura.Should().BeNull();
    }

    [Fact]
    public async Task FinalizeGhostPayment_NoGeneraTicketEnSQLite()
    {
        // Arrange: Mesa Ghost con items
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SoftwareHosteleria.Infrastructure.Persistence.ApplicationDbContext>();
        var ghostService = scope.ServiceProvider.GetRequiredService<GhostModeService>();

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = new Random().Next(2000, 2999),
            Estado = EstadoMesa.Ocupada,
            Comensales = 99,
            CodigoComando = "1234",
            TenantId = TestTenantContext.TestTenantA
        };

        var product = new Producto
        {
            Nombre = $"Producto Ghost {Guid.NewGuid()}",
            Precio = 5.00m,
            TenantId = TestTenantContext.TestTenantA,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        mesa.Items.Add(new PedidoItem
        {
            NombreProducto = product.Nombre,
            Cantidad = 1,
            PrecioUnitario = 5.00m,
            TenantId = TestTenantContext.TestTenantA,
            ProductoId = product.Id
        });

        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        _factory.GhostStorageMock.GetAsync<GhostModeService.GhostData>(Arg.Any<string>())
            .Returns(new GhostModeService.GhostData(
                mesaId, mesa.Numero, new List<object>(), 5.0m, DateTime.UtcNow));

        // Act
        await ghostService.FinalizeGhostPaymentAsync(mesaId);

        // Assert: NO debe haber ningún Ticket en SQLite para esta mesa
        var ticketsEnSQLite = await db.Tickets
            .Where(t => t.MesaId == mesaId)
            .ToListAsync();

        ticketsEnSQLite.Should().BeEmpty(
            "El flujo B (Ghost) NUNCA debe generar tickets en la base de datos legal (Rule III/IV).");
    }
}
