using FluentAssertions;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.IntegrationTests.Fixtures;
using System.Net.Http.Json;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Controllers;

/// <summary>
/// Tests de integración para MesasController usando la nueva infraestructura
/// con SQLite In-Memory, TenantContext controlable y mocks de infraestructura externa.
/// </summary>
public class MesasControllerTests : IClassFixture<HosteleriaWebApplicationFactory>
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private readonly HttpClient _client;

    private static readonly System.Text.Json.JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public MesasControllerTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;

        // Inyectar X-Tenant-Id en cada request para que el middleware lo acepte
        _client = _factory.CreateClient();
        _client.DefaultRequestHeaders.Add("X-Tenant-Id", TestTenantContext.TestTenantA.ToString());
    }

    [Fact]
    public async Task GetAll_RetornaOk_ConBdEfimera()
    {
        // Arrange: Insertar una mesa de prueba en la BD In-Memory
        using (var db = _factory.CreateDbContext())
        {
            var exists = db.Mesas.Any(m => m.TenantId == TestTenantContext.TestTenantA);
            if (!exists)
            {
                db.Mesas.Add(new Mesa
                {
                    Id = Guid.NewGuid(),
                    TenantId = TestTenantContext.TestTenantA,
                    Numero = 1,
                    Nombre = "Test Mesa 1"
                });
                await db.SaveChangesAsync();
            }
        }

        // Act
        var response = await _client.GetAsync("/api/mesas");

        // Assert
        response.EnsureSuccessStatusCode();
        var mesas = await response.Content.ReadFromJsonAsync<IReadOnlyList<MesaDto>>(JsonOptions);
        mesas.Should().NotBeNull();
        mesas!.Count.Should().BeGreaterThan(0, "debe haber al menos la mesa insertada en la BD efímera");
    }

    [Fact]
    public async Task GetById_RetornaNotFound_SiMesaNoExiste()
    {
        // Arrange
        var idInexistente = Guid.NewGuid();

        // Act
        var response = await _client.GetAsync($"/api/mesas/{idInexistente}");

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAll_NoRetornaMesasDeOtroTenant()
    {
        // Arrange: Insertar una mesa para TenantB directamente en la BD
        using (var db = _factory.CreateDbContext())
        {
            db.Mesas.Add(new Mesa
            {
                Id = Guid.NewGuid(),
                TenantId = TestTenantContext.TestTenantB, // Otro tenant
                Numero = 999,
                Nombre = "Mesa del Tenant B"
            });
            await db.SaveChangesAsync();
        }

        // Act: El client envía X-Tenant-Id de TenantA → no debería ver esta mesa
        var response = await _client.GetAsync("/api/mesas");
        response.EnsureSuccessStatusCode();

        var mesas = await response.Content.ReadFromJsonAsync<IReadOnlyList<MesaDto>>(JsonOptions);

        // Assert: Ninguna mesa del response debería tener Numero 999
        mesas.Should().NotBeNull();
        mesas!.Should().NotContain(m => m.Numero == 999,
            "el filtro de TenantId debe impedir que se vean mesas de otro tenant (DEV-05)");
    }
}
