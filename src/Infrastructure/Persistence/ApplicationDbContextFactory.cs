using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Infrastructure.Persistence;

/// <summary>
/// Usado exclusivametne por las herramientas EF Core (CLI) en tiempo de diseño.
/// Permite generar migraciones sin necesidad de levantar el Host y ejecutar Program.cs,
/// evitando fallos de conexión a Docker si la BD aún no está disponible.
/// </summary>
public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        
        // Dummy connection string solo para que el tool sepa el dialecto (Npgsql)
        optionsBuilder.UseNpgsql("Host=localhost;Database=hosteleria;Username=postgres;Password=supersecretpassword");

        return new ApplicationDbContext(optionsBuilder.Options, new DummyTenantContext());
    }

    private class DummyTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.Empty;
        public LicenseType LicenseType { get; set; } = LicenseType.FULL;
        public bool IsOperationalActive { get; set; } = true;
    }
}
