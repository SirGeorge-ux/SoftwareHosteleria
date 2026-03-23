using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    private readonly ITenantContext _tenantContext;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext)
        : base(options)
    {
        _tenantContext = tenantContext;
    }

    public DbSet<DeviceLicense> DeviceLicenses => Set<DeviceLicense>();
    public DbSet<OperationalSchedule> OperationalSchedules => Set<OperationalSchedule>();
    public DbSet<Mesa> Mesas => Set<Mesa>();
    public DbSet<Producto> Productos => Set<Producto>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<ProductoCategoria> ProductoCategorias => Set<ProductoCategoria>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<PedidoItem> PedidoItems => Set<PedidoItem>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketLinea> TicketLineas => Set<TicketLinea>();
    public DbSet<Comanda> Comandas => Set<Comanda>();
    public DbSet<ComandaLinea> ComandaLineas => Set<ComandaLinea>();

    public Guid CurrentTenantId => _tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Relación N:M explícita para Regla I (SaaS Multi-tenant)
        modelBuilder.Entity<ProductoCategoria>(entity =>
        {
            entity.HasKey(pc => new { pc.ProductoId, pc.CategoriaId });
            
            entity.HasOne(pc => pc.Producto)
                .WithMany(p => p.ProductoCategorias)
                .HasForeignKey(pc => pc.ProductoId);
                
            entity.HasOne(pc => pc.Categoria)
                .WithMany(c => c.ProductoCategorias)
                .HasForeignKey(pc => pc.CategoriaId);
        });

        // Producto
        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Nombre }).IsUnique();
        });

        // Categoria
        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Nombre }).IsUnique();
        });

        // Mesa
        modelBuilder.Entity<Mesa>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Numero }).IsUnique();
        });
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>()
            .Where(e => e.State == EntityState.Added && e.Entity.TenantId == Guid.Empty))
        {
            entry.Entity.TenantId = CurrentTenantId;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
