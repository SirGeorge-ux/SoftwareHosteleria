using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace SoftwareHosteleria.Infrastructure.Seed;

public static class DatabaseSeeder
{
    private static readonly Guid DevTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid TestTenantId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using (var scopeCheck = serviceProvider.CreateScope())
        {
            var context = scopeCheck.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (await context.Categorias.AnyAsync()) return;
        }

        Console.WriteLine("[SEED] Iniciando seeding de dual tenants...");

        // TENANT 1: SuperAdmin (FULL)
        using (var scope1 = serviceProvider.CreateScope())
        {
            var context1 = scope1.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantContext1 = scope1.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext1.TenantId = DevTenantId;
            await SeedTenantAsync(context1, DevTenantId, LicenseType.FULL, 24, "SuperAdmin");
        }

        // TENANT 2: Prueba 8h (PUB/RESTAURANT)
        using (var scope2 = serviceProvider.CreateScope())
        {
            var context2 = scope2.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var tenantContext2 = scope2.ServiceProvider.GetRequiredService<ITenantContext>();
            tenantContext2.TenantId = TestTenantId;
            await SeedTenantAsync(context2, TestTenantId, LicenseType.RESTAURANT, 8, "Prueba 8h");
        }

        Console.WriteLine("[SEED] Seeding completado exitosamente.");
    }

    private static async Task SeedTenantAsync(ApplicationDbContext context, Guid tenantId, LicenseType type, int hours, string prefix)
    {
        Console.WriteLine($"[SEED] -> {tenantId} ({prefix}) [ContextID: {context.CurrentTenantId}]");
        var categorias = CreateCategorias(tenantId);
        var productos = CreateProductos(categorias, tenantId);
        var mesas = CreateMesas(tenantId, prefix);
        var empleados = CreateEmpleados(tenantId, prefix);
        var license = CreateLicense(tenantId, type, hours);
        var businessProfile = CreateBusinessProfile(tenantId, prefix);

        await context.Categorias.AddRangeAsync(categorias);
        await context.Productos.AddRangeAsync(productos);
        var relaciones = productos.SelectMany(p => p.ProductoCategorias).ToList();
        await context.ProductoCategorias.AddRangeAsync(relaciones);

        await context.Mesas.AddRangeAsync(mesas);
        await context.Empleados.AddRangeAsync(empleados);
        await context.DeviceLicenses.AddAsync(license);
        await context.BusinessProfiles.AddAsync(businessProfile);
        
        var count = await context.SaveChangesAsync();
        Console.WriteLine($"[SEED] OK: {tenantId} - {count} registros (Context used: {context.CurrentTenantId})");
    }

    private static List<Categoria> CreateCategorias(Guid tenantId)
    {
        return new List<Categoria>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "BEBIDAS", ColorHex = "#2E8B57", Orden = 1 },
            new() { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "VINOS", ColorHex = "#800000", Orden = 2 },
            new() { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "COCINA", ColorHex = "#FF4500", Orden = 3 }
        };
    }

    private static List<Producto> CreateProductos(List<Categoria> categorias, Guid tenantId)
    {
        var productos = new List<Producto>();
        var cBebidas = categorias.First(c => c.Nombre == "BEBIDAS");
        var cCocina = categorias.First(c => c.Nombre == "COCINA");

        var pAgua = new Producto { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "Agua", Precio = 1.50m, Activo = true, Orden = 1 };
        pAgua.ProductoCategorias.Add(new ProductoCategoria { ProductoId = pAgua.Id, CategoriaId = cBebidas.Id, TenantId = tenantId });
        productos.Add(pAgua);

        var pCerveza = new Producto { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "Cerveza", Precio = 2.50m, Activo = true, Orden = 2 };
        pCerveza.ProductoCategorias.Add(new ProductoCategoria { ProductoId = pCerveza.Id, CategoriaId = cBebidas.Id, TenantId = tenantId });
        productos.Add(pCerveza);

        var pPatatas = new Producto { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "Patatas Bravas", Precio = 4.50m, Activo = true, Orden = 1 };
        pPatatas.ProductoCategorias.Add(new ProductoCategoria { ProductoId = pPatatas.Id, CategoriaId = cCocina.Id, TenantId = tenantId });
        productos.Add(pPatatas);

        var pSolomillo = new Producto { Id = Guid.NewGuid(), TenantId = tenantId, Nombre = "Solomillo Rockeford", Precio = 12.00m, Activo = true, Orden = 2 };
        pSolomillo.ProductoCategorias.Add(new ProductoCategoria { ProductoId = pSolomillo.Id, CategoriaId = cCocina.Id, TenantId = tenantId });
        productos.Add(pSolomillo);

        return productos;
    }

    private static List<Mesa> CreateMesas(Guid tenantId, string prefix)
    {
        var mesas = new List<Mesa>();
        for (int i = 1; i <= 5; i++)
        {
            mesas.Add(new Mesa { Id = Guid.NewGuid(), TenantId = tenantId, Numero = i, Nombre = $"{prefix} M{i}" });
        }
        return mesas;
    }

    private static List<Empleado> CreateEmpleados(Guid tenantId, string prefix)
    {
        return new List<Empleado>
        {
            new() { 
                Id = Guid.NewGuid(), 
                TenantId = tenantId, 
                Nombre = $"{prefix} Admin", 
                HashSHA256 = "ADMIN_SECURE_HASH",
                Rol = "Gerente",
                Activo = true,
                Pin = "1234"
            }
        };
    }

    private static DeviceLicense CreateLicense(Guid tenantId, LicenseType type, int hours)
    {
        var license = new DeviceLicense
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Type = type,
            ContractedHours = hours,
            IsActive = true
        };

        license.Schedules.Add(new OperationalSchedule
        {
            Id = Guid.NewGuid(),
            DeviceLicenseId = license.Id,
            TenantId = tenantId,
            StartTime = new TimeSpan(0, 0, 0),
            EndTime = new TimeSpan(23, 59, 59)
        });

        return license;
    }

    private static BusinessProfile CreateBusinessProfile(Guid tenantId, string prefix)
    {
        return new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RazonSocial = $"{prefix} Hostelería S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Gran Vía, 42",
            CodigoPostal = "28013",
            Ciudad = "Madrid",
            Provincia = "Madrid",
            Pais = "España",
            SerieFactura = "F2026-",
            SerieFacturaSimplificada = "FS2026-",
            IvaPorDefecto = 10m
        };
    }
}
