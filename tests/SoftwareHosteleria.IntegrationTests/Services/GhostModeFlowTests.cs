using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Application.Services;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Tenant;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Services;

public class GhostModeFlowTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly IGhostStorage _ghostMock = Substitute.For<IGhostStorage>();
    private readonly IMongoStorage _mongoMock = Substitute.For<IMongoStorage>();
    private readonly IEncryptionService _encryptionMock = Substitute.For<IEncryptionService>();

    public GhostModeFlowTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Rule III & V: Sustituir con mocks para verificar ejecuciones sin rastro real
                services.RemoveAll<IGhostStorage>();
                services.AddSingleton<IGhostStorage>(_ghostMock);
                
                services.RemoveAll<IMongoStorage>();
                services.AddSingleton<IMongoStorage>(_mongoMock);

                services.RemoveAll<IEncryptionService>();
                services.AddSingleton<IEncryptionService>(_encryptionMock);
            });
        });
    }

    [Fact]
    public async Task FinalizeGhostPayment_DebeAnonimizarYBorrarRastroPorCompleto()
    {
        // 1. Arrange: Preparar una mesa en SQLite con items
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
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
            TenantId = tenantId,
        };
        
        var productName = $"Copa Balon {Guid.NewGuid()}";
        var product = new Producto 
        { 
            Nombre = productName, 
            Precio = 12.50m, 
            TenantId = mesa.TenantId,
            Activo = true
        };
        db.Productos.Add(product);
        await db.SaveChangesAsync();

        mesa.Items.Add(new PedidoItem 
        { 
            NombreProducto = productName, 
            Cantidad = 2, 
            PrecioUnitario = 12.50m, 
            TenantId = mesa.TenantId,
            ProductoId = product.Id
        });
        
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Simular que Redis tiene los datos del ticket volátil (Rule III)
        _ghostMock.GetAsync<GhostModeService.GhostData>(Arg.Any<string>())
            .Returns(new GhostModeService.GhostData(mesaId, mesa.Numero, new List<object>(), 25.0m, DateTime.UtcNow));
        
        _encryptionMock.EncryptAsync(Arg.Any<string>()).Returns("ENCRYPTED_DATA_RESULT");

        // 2. Act: Finalizar el pago fantasma
        await ghostService.FinalizeGhostPaymentAsync(mesaId);

        // 3. Assert: LA PRUEBA DE FUEGO (REGLA III)

        // A. Se guardó anonimizado en MongoDB (Rule V)
        await _mongoMock.Received(1).SaveEncryptedTicketAsync(Arg.Any<string>(), Arg.Is<object>(o => o.ToString()!.Contains("ENCRYPTED_DATA_RESULT")));

        // B. Se borró de Redis inmediatamente (Rule III - Persistencia volátil)
        await _ghostMock.Received(1).RemoveAsync($"ghost:mesa:{mesaId}");

        // C. Se borró de SQLite por completo (No deja rastro legal)
        var mesaFinal = await db.Mesas.Include(m => m.Items).FirstOrDefaultAsync(m => m.Id == mesaId);
        mesaFinal.Should().NotBeNull();
        mesaFinal.Estado.Should().Be(EstadoMesa.Libre);
        mesaFinal.Items.Should().BeEmpty("Porque el Modo Fantasma no deja rastro de los items en SQL según la Regla III.");
        mesaFinal.Comensales.Should().Be(0);
        mesaFinal.CodigoComando.Should().BeNull();
        mesaFinal.HoraApertura.Should().BeNull();
    }
}
