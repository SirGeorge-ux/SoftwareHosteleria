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
    public DbSet<BusinessProfile> BusinessProfiles => Set<BusinessProfile>();

    public Guid CurrentTenantId => _tenantContext.TenantId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── DEV-05 FIX: Global Query Filters por TenantId ────────────
        // Regla I §1: "Las consultas en el DbContext deben incluir un filtro global
        // obligatorio por TenantId; cualquier omisión es un fallo crítico de seguridad."
        modelBuilder.Entity<Mesa>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Producto>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Categoria>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<ProductoCategoria>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Empleado>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<PedidoItem>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Ticket>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<TicketLinea>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<Comanda>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<ComandaLinea>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<DeviceLicense>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<OperationalSchedule>().HasQueryFilter(e => e.TenantId == CurrentTenantId);
        modelBuilder.Entity<BusinessProfile>().HasQueryFilter(e => e.TenantId == CurrentTenantId);

        // ── Relación N:M explícita ───────────────────────────────────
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

        // ── Índices únicos scoped por TenantId ───────────────────────
        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Nombre }).IsUnique();
        });

        modelBuilder.Entity<Categoria>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Nombre }).IsUnique();
        });

        modelBuilder.Entity<Mesa>(entity =>
        {
            entity.HasIndex(e => new { e.TenantId, e.Numero }).IsUnique();
        });

        // Un único BusinessProfile por Tenant (1:1)
        modelBuilder.Entity<BusinessProfile>(entity =>
        {
            entity.HasIndex(e => e.TenantId).IsUnique();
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
