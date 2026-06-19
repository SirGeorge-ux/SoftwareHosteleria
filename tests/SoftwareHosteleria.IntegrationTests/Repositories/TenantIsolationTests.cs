using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.IntegrationTests.Fixtures;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Repositories;

/// <summary>
/// Batch 3: Validación del aislamiento multi-tenant a nivel de DbContext.
///
/// El HosteleriaWebApplicationFactory registra un único TestTenantContext como Scoped,
/// compartiendo la misma instancia entre todos los scopes. Esto implica que las
/// operaciones deben serializarse: cambiar TenantId en el contexto compartido afecta
/// inmediatamente a todos los DbContexts activos.
///
/// Regla I §1: "Las consultas deben filtrar por TenantId; cualquier omisión es
/// un fallo crítico de seguridad."
/// </summary>
public class TenantIsolationTests : IClassFixture<HosteleriaWebApplicationFactory>, IDisposable
{
    private readonly HosteleriaWebApplicationFactory _factory;
    private static readonly Guid TenantA = TestTenantContext.TestTenantA;
    private static readonly Guid TenantB = TestTenantContext.TestTenantB;

    public TenantIsolationTests(HosteleriaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    // ─────────────────────────────────────────────────────────────────
    // Test 1: GlobalQueryFilter — TenantA no puede ver datos de TenantB
    // ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task GlobalQueryFilter_TenantA_CannotSeeTenantB_Mesas()
    {
        // Arrange: Insertar una mesa para cada tenant
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ctx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var mesaIdA = Guid.NewGuid();
        var mesaIdB = Guid.NewGuid();

        // Insertar mesa TenantA
        ctx.TenantId = TenantA;
        db.Mesas.Add(new Mesa
        {
            Id = mesaIdA,
            Numero = 101,
            Estado = EstadoMesa.Libre,
            TenantId = TenantA
        });
        await db.SaveChangesAsync();

        // Insertar mesa TenantB
        ctx.TenantId = TenantB;
        db.Mesas.Add(new Mesa
        {
            Id = mesaIdB,
            Numero = 201,
            Estado = EstadoMesa.Libre,
            TenantId = TenantB
        });
        await db.SaveChangesAsync();

        // Act & Assert: Como TenantA → solo ve su mesa
        ctx.TenantId = TenantA;
        var mesasA = await db.Mesas.ToListAsync();
        mesasA.Should().HaveCount(1, "el Global Query Filter debe ocultar los datos de TenantB");
        mesasA[0].TenantId.Should().Be(TenantA);
        mesasA[0].Id.Should().Be(mesaIdA);

        // Act & Assert: Como TenantB → solo ve su mesa
        ctx.TenantId = TenantB;
        var mesasB = await db.Mesas.ToListAsync();
        mesasB.Should().HaveCount(1, "el Global Query Filter debe ocultar los datos de TenantA");
        mesasB[0].TenantId.Should().Be(TenantB);
        mesasB[0].Id.Should().Be(mesaIdB);
    }

    // ─────────────────────────────────────────────────────────────────
    // Test 2: SaveChangesAsync asigna TenantId automáticamente
    // ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task SaveChangesAsync_AutomaticallyAssigns_TenantId()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ctx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        ctx.TenantId = TenantA;

        var mesaId = Guid.NewGuid();
        var mesa = new Mesa
        {
            Id = mesaId,
            Numero = 301,
            Estado = EstadoMesa.Libre
            // ⚠️ TenantId NO se asigna explícitamente — Guid.Empty
        };

        // Act
        db.Mesas.Add(mesa);
        await db.SaveChangesAsync();

        // Assert
        var saved = await db.Mesas
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(m => m.Id == mesaId);

        saved.Should().NotBeNull();
        saved!.TenantId.Should().Be(TenantA,
            "SaveChangesAsync debe asignar CurrentTenantId a entidades con TenantId == Guid.Empty");
        saved.TenantId.Should().NotBe(Guid.Empty);
    }

    // ─────────────────────────────────────────────────────────────────
    // Test 3: IgnoreQueryFilters permite acceso admin cross-tenant
    // ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task IgnoreQueryFilters_AllowsAdmin_AccessCrossTenant()
    {
        // Arrange: Insertar mesas para ambos tenants
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ctx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        var mesaIdA = Guid.NewGuid();
        var mesaIdB = Guid.NewGuid();

        ctx.TenantId = TenantA;
        db.Mesas.Add(new Mesa
        {
            Id = mesaIdA,
            Numero = 401,
            Estado = EstadoMesa.Libre,
            TenantId = TenantA
        });

        // Insertar mesa para TenantB incluso con contexto TenantA (TenantId explícito)
        db.Mesas.Add(new Mesa
        {
            Id = mesaIdB,
            Numero = 501,
            Estado = EstadoMesa.Libre,
            TenantId = TenantB
        });
        await db.SaveChangesAsync();

        // Act & Assert: Sin IgnoreQueryFilters → solo TenantA
        ctx.TenantId = TenantA;
        var filtered = await db.Mesas.ToListAsync();
        filtered.Should().HaveCount(1, "el filtro global debe ocultar la mesa de TenantB");
        filtered[0].Id.Should().Be(mesaIdA);
        filtered[0].TenantId.Should().Be(TenantA);

        // Act & Assert: Con IgnoreQueryFilters → ve TODAS las mesas
        var all = await db.Mesas.IgnoreQueryFilters().ToListAsync();
        all.Should().HaveCount(2, "IgnoreQueryFilters debe devolver datos de todos los tenants");
        all.Should().Contain(m => m.Id == mesaIdA);
        all.Should().Contain(m => m.Id == mesaIdB);
    }

    // ─────────────────────────────────────────────────────────────────
    // Test 4: BusinessProfile único por TenantId
    // ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task BusinessProfile_TenantId_MustBeUnique()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ctx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        ctx.TenantId = TenantA;

        var bp1 = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            RazonSocial = "Bar Test Uno S.L.",
            CifNif = "A12345678",
            DireccionFiscal = "Calle Test 1",
            CodigoPostal = "28001",
            Ciudad = "Madrid",
            Provincia = "Madrid",
            Pais = "España",
            SerieFactura = "F2026-",
            SerieFacturaSimplificada = "FS2026-",
            IvaPorDefecto = 10m
        };
        db.BusinessProfiles.Add(bp1);
        await db.SaveChangesAsync();

        // Act: Insertar un segundo BusinessProfile con el mismo TenantId
        var bp2 = new BusinessProfile
        {
            Id = Guid.NewGuid(),
            TenantId = TenantA,
            RazonSocial = "Bar Test Dos S.L.",
            CifNif = "B12345678",
            DireccionFiscal = "Calle Test 2",
            CodigoPostal = "28002",
            Ciudad = "Barcelona",
            Provincia = "Barcelona",
            Pais = "España",
            SerieFactura = "F2026-BIS",
            SerieFacturaSimplificada = "FS2026-BIS",
            IvaPorDefecto = 21m
        };
        db.BusinessProfiles.Add(bp2);

        var act = async () => await db.SaveChangesAsync();

        // Assert: Debe fallar por índice único en TenantId
        // SQLite in-memory con EF Core lanza DbUpdateException en violaciones de unique constraint.
        await act.Should().ThrowAsync<DbUpdateException>(
            "el índice único HasIndex(e => e.TenantId).IsUnique() debe impedir " +
            "más de un BusinessProfile por tenant");
    }

    // ─────────────────────────────────────────────────────────────────
    // Test 5: Entidad nueva sin TenantId recibe el del contexto
    // ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task NewEntity_MissingTenantId_GetsAssignedFromContext()
    {
        // Arrange: Contexto configurado como TenantB
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ctx = scope.ServiceProvider.GetRequiredService<ITenantContext>();

        ctx.TenantId = TenantB;

        var producto = new Producto
        {
            Nombre = $"Producto TenantB {Guid.NewGuid()}",
            Precio = 15.50m,
            Activo = true
            // ⚠️ TenantId NO se asigna explícitamente — Guid.Empty
        };

        // Act
        db.Productos.Add(producto);
        await db.SaveChangesAsync();

        // Assert: TenantId asignado por SaveChangesAsync
        producto.TenantId.Should().Be(TenantB,
            "SaveChangesAsync debe asignar CurrentTenantId (TenantB) a la entidad nueva");

        // Verificar que la entidad implementa ITenantEntity
        producto.Should().BeAssignableTo<ITenantEntity>(
            "todas las entidades de dominio deben implementar ITenantEntity");

        // Verificar lectura desde BD
        var saved = await db.Productos
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(p => p.Nombre == producto.Nombre);

        saved.Should().NotBeNull();
        saved!.TenantId.Should().Be(TenantB);
    }

    // ─────────────────────────────────────────────────────────────────
    // Cleanup: eliminar datos insertados para evitar contaminación cruzada
    // ─────────────────────────────────────────────────────────────────

    public void Dispose()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.Mesas.RemoveRange(db.Mesas.IgnoreQueryFilters().Where(m =>
            m.TenantId == TenantA || m.TenantId == TenantB));
        db.Productos.RemoveRange(db.Productos.IgnoreQueryFilters().Where(p =>
            p.TenantId == TenantA || p.TenantId == TenantB));
        db.BusinessProfiles.RemoveRange(db.BusinessProfiles.IgnoreQueryFilters().Where(bp =>
            bp.TenantId == TenantA || bp.TenantId == TenantB));
        db.SaveChanges();

        GC.SuppressFinalize(this);
    }
}
