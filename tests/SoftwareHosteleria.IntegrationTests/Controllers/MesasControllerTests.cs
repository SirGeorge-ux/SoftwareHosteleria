using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using SoftwareHosteleria.Application.DTOs;
using System.Net.Http.Json;
using Xunit;
using NSubstitute;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SoftwareHosteleria.IntegrationTests.Controllers;

public class MesasControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private static readonly System.Text.Json.JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
    };

    public MesasControllerTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory.WithWebHostBuilder(builder => 
        {
            builder.ConfigureTestServices(services => 
            {
                // Rule III & V: Mocking external infrastructure for fast/isolated tests
                services.RemoveAll<IGhostStorage>();
                services.AddSingleton<IGhostStorage>(Substitute.For<IGhostStorage>());
                
                services.RemoveAll<IMongoStorage>();
                services.AddSingleton<IMongoStorage>(Substitute.For<IMongoStorage>());
            });
        });
    }

    [Fact]
    public async Task GetAll_RetornaOk()
    {
        // Arrange
        var client = _factory.CreateClient();

        // Act
        var response = await client.GetAsync("/api/mesas");

        // Assert
        response.EnsureSuccessStatusCode();
        var mesas = await response.Content.ReadFromJsonAsync<IReadOnlyList<MesaDto>>(_jsonOptions);
        mesas.Should().NotBeNull();
        mesas.Count.Should().BeGreaterThan(0); // El seeder debería haber creado algunas
    }

    [Fact]
    public async Task GetById_RetornaNotFound_SiMesaNoExiste()
    {
        // Arrange
        var client = _factory.CreateClient();
        var idInexistente = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/mesas/{idInexistente}");

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.NotFound);
    }
}
