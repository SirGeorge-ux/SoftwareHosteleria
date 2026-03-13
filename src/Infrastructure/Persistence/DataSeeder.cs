using System;
using System.Linq;
using System.Threading.Tasks;
using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Infrastructure.Persistence
{
    public static class DataSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            // Nos aseguramos de que la base de datos exista
            await context.Database.EnsureCreatedAsync();

            // Solo insertamos si el catálogo está vacío
            if (!context.Productos.Any())
            {
                // 1. Agua (Bebida de alta rotación, sin validación estricta de duplicados)
                var agua = new Producto(Guid.NewGuid(), "Agua Mineral 50cl", "Bebida", requiereValidacionDuplicado: false);
                agua.AsignarPrecio("Día", 1.50m);
                agua.AsignarPrecio("Tardeo", 1.50m);
                agua.AsignarPrecio("Noche", 2.00m);

                // 2. Cerveza (Bebida, precios dinámicos según el modo)
                var cerveza = new Producto(Guid.NewGuid(), "Cerveza de Barril (Caña)", "Bebida", requiereValidacionDuplicado: false);
                cerveza.AsignarPrecio("Día", 2.00m);
                cerveza.AsignarPrecio("Tardeo", 2.50m);
                cerveza.AsignarPrecio("Noche", 3.00m);

                // 3. Gintonic (Combinado, CON validación de duplicados y control de comensales)
                var gintonic = new Producto(Guid.NewGuid(), "Gintonic Puerto de Indias", "Combinado", requiereValidacionDuplicado: true);
                gintonic.AsignarPrecio("Día", 6.00m);
                gintonic.AsignarPrecio("Tardeo", 7.00m);
                gintonic.AsignarPrecio("Noche", 8.00m);

                // Guardamos en la base de datos PostgreSQL
                context.Productos.AddRange(agua, cerveza, gintonic);
                await context.SaveChangesAsync();
                
                Console.WriteLine("✅ SEEDER: Catálogo de productos inicializado con éxito (Agua, Cerveza, Gintonic).");
            }
        }
    }
}