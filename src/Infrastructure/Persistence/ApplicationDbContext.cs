using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Infrastructure.Persistence
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Mesa> Mesas { get; set; }
        public DbSet<Producto> Productos { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuración de la Entidad Mesa
            modelBuilder.Entity<Mesa>(entity =>
            {
                entity.ToTable("Mesas");
                entity.HasKey(e => e.Id);
                
                entity.OwnsMany(m => m.Items, item => 
                {
                    item.ToTable("PedidoItems"); // Creamos una tabla real para las bebidas/platos
                    item.WithOwner().HasForeignKey("MesaId"); // La clave foránea oculta
                    item.HasKey(i => i.Id);
                    item.Property(i => i.Precio).HasColumnType("decimal(18,2)");
                });
                // FILTRO CRÍTICO: Por defecto, el sistema ignora lo que es Modo Fantasma
                // Esto protege al cliente en auditorías accidentales
                entity.HasQueryFilter(m => !m.EsModoFantasma);
            });

            // Configuración de la Entidad Producto y sus Precios
            modelBuilder.Entity<Producto>(entity =>
            {
                entity.ToTable("Productos");
                entity.HasKey(e => e.Id);
                
                // Le decimos a EF que los precios le "pertenecen" al producto (Value Object)
                entity.OwnsMany(p => p.Precios, precio => 
                {
                    precio.ToTable("ProductoPrecios"); // Creará una tabla separada para los precios
                    precio.WithOwner().HasForeignKey("ProductoId");
                    precio.Property(p => p.Franja).IsRequired();
                    precio.Property(p => p.Valor).HasColumnType("decimal(18,2)"); // Formato moneda
                });
            });
        }

        // Método para guardar asegurando la discreción técnica
        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            // Aquí podríamos añadir lógica para que si EsModoFantasma es true, 
            // los logs de auditoría de Entity Framework no registren la transacción
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}