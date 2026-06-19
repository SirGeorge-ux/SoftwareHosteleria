using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.IntegrationTests.Fixtures;

/// <summary>
/// Factory personalizada que reconfigura la aplicación para tests de integración:
///   1. Reemplaza el DbContext de producción con SQLite In-Memory (conexión persistente).
///   2. Inyecta un TestTenantContext controlable en vez del middleware real.
///   3. Sustituye IDiagnosticCache, IMongoStorage e IEncryptionService con NSubstitute mocks
///      para evitar dependencias de Redis, MongoDB y el microservicio Go.
///   4. Sustituye ILegalService para desacoplar del servicio de cifrado externo.
///
/// Uso: Implementar IClassFixture&lt;HosteleriaWebApplicationFactory&gt; en las clases de test.
/// </summary>
public class HosteleriaWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Conexión compartida que mantiene viva la BD In-Memory durante toda la suite.</summary>
    private readonly SqliteConnection _connection;

    /// <summary>TenantContext inyectado en el DI — los tests pueden modificar sus propiedades.</summary>
    public TestTenantContext TenantContext { get; } = new();

    // ─── Mocks de infraestructura externa (Rule III & V) ─────
    public IMongoStorage MongoStorageMock { get; } = Substitute.For<IMongoStorage>();
    public IEncryptionService EncryptionServiceMock { get; } = Substitute.For<IEncryptionService>();
    public ILegalService LegalServiceMock { get; } = Substitute.For<ILegalService>();
    public IDiagnosticCache DiagnosticCacheMock { get; } = Substitute.For<IDiagnosticCache>();

    public HosteleriaWebApplicationFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        // Default mock behaviors
        EncryptionServiceMock.EncryptAsync(Arg.Any<string>()).Returns("TEST_ENCRYPTED_PAYLOAD");
        EncryptionServiceMock.DecryptAsync(Arg.Any<string>()).Returns("TEST_DECRYPTED_PAYLOAD");
        EncryptionServiceMock.GenerateHashAsync(Arg.Any<string>()).Returns("TEST_HASH_SHA256");
        LegalServiceMock.GetLastTicketHashAsync(Arg.Any<string>()).Returns("PREVIOUS_HASH");
        LegalServiceMock.GenerateTicketHashAsync(
            Arg.Any<long>(), Arg.Any<decimal>(), Arg.Any<string?>(), Arg.Any<DateTime>()
        ).Returns("CURRENT_HASH");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            // ── 1. Reemplazar DbContext por SQLite In-Memory ──────────
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();

            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlite(_connection));

            // ── 2. Reemplazar ITenantContext con nuestro mock controlable ──
            services.RemoveAll<ITenantContext>();
            services.AddScoped<ITenantContext>(_ => TenantContext);

            // ── 3. Reemplazar servicios de infraestructura externa ──
            services.RemoveAll<IMongoStorage>();
            services.AddSingleton(MongoStorageMock);

            services.RemoveAll<IEncryptionService>();
            services.AddSingleton(EncryptionServiceMock);

            services.RemoveAll<ILegalService>();
            services.AddSingleton(LegalServiceMock);

            // ── Replace IDiagnosticCache to avoid Redis dependency ──
            services.RemoveAll<IDiagnosticCache>();
            services.AddSingleton(DiagnosticCacheMock);

            // ── 4. Crear esquema en la BD efímera ──────────────────
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.EnsureCreated();
        });
    }

    /// <summary>
    /// Crea un scope fresco para acceder al DbContext directamente en los tests.
    /// Ideal para hacer asserts sobre el estado de la BD tras una operación HTTP.
    /// </summary>
    public ApplicationDbContext CreateDbContext()
    {
        var scope = Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Close();
            _connection.Dispose();
        }
    }
}
