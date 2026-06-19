using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.IntegrationTests.Fixtures;

/// <summary>
/// Fixture que gestiona una conexión SQLite In-Memory persistente.
/// 
/// Problema que resuelve: SQLite destruye la BD en memoria cuando se cierra la última conexión.
/// Al mantener una conexión abierta durante la vida del fixture, garantizamos que:
///   1. El esquema se genera una sola vez con EnsureCreated.
///   2. Cada test puede crear un scope con nuevo DbContext apuntando a la misma BD.
///   3. Al final de la vida del fixture, la conexión se cierra, eliminando todo.
///
/// Se implementa IDisposable para que xUnit la destruya automáticamente.
/// </summary>
public class TestDatabaseFixture : IDisposable
{
    /// <summary>Conexión compartida que mantiene viva la BD In-Memory.</summary>
    public SqliteConnection Connection { get; }

    /// <summary>Opciones de DbContext pre-configuradas con la conexión compartida.</summary>
    public DbContextOptions<ApplicationDbContext> DbContextOptions { get; }

    public TestDatabaseFixture()
    {
        // DataSource=:memory: crea una BD efímera que vive mientras la conexión esté abierta
        Connection = new SqliteConnection("DataSource=:memory:");
        Connection.Open();

        DbContextOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(Connection)
            .Options;

        // Ejecutar EnsureCreated para que el esquema (tablas, índices) se genere en memoria.
        // Aquí usamos un TenantContext dummy solo para satisfacer el constructor del DbContext.
        var tenantContext = new TestTenantContext();
        using var context = new ApplicationDbContext(DbContextOptions, tenantContext);
        context.Database.EnsureCreated();
    }

    /// <summary>
    /// Crea un nuevo ApplicationDbContext vinculado a la BD In-Memory compartida,
    /// con el TenantId proporcionado o el default (TenantA).
    /// </summary>
    public ApplicationDbContext CreateContext(TestTenantContext? tenantContext = null)
    {
        return new ApplicationDbContext(DbContextOptions, tenantContext ?? new TestTenantContext());
    }

    public void Dispose()
    {
        Connection.Close();
        Connection.Dispose();
        GC.SuppressFinalize(this);
    }
}
