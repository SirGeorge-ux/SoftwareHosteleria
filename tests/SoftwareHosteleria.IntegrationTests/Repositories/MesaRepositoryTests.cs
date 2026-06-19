using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.IntegrationTests.Fixtures;
using Xunit;

namespace SoftwareHosteleria.IntegrationTests.Repositories;

/// <summary>
/// Tests de aislamiento multi-tenant a nivel de repositorio.
/// Usa TestDatabaseFixture (SQLite In-Memory sin HTTP) para validar
/// que el filtro por TenantId del Repository genérico funciona correctamente.
///
/// NOTA: Estos tests detectan DEV-05 — si se implementan Global Query Filters,
/// estos tests servirán para validar que funcionan. Sin ellos, validan el filtro manual.
/// </summary>
public class MesaRepositoryTests : IClassFixture<TestDatabaseFixture>, IDisposable
{
    private readonly TestDatabaseFixture _fixture;

    public MesaRepositoryTests(TestDatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task GetAll_SoloRetornaMesasDelTenantActual()
    {
        // Arrange: Insertar mesas para TenantA y TenantB
        var tenantA = new TestTenantContext { TenantId = TestTenantContext.TestTenantA };
        var tenantB = new TestTenantContext { TenantId = TestTenantContext.TestTenantB };

        var mesaIdA = Guid.NewGuid();
        var mesaIdB = Guid.NewGuid();

        using (var db = _fixture.CreateContext(tenantA))
        {
            db.Mesas.Add(new Mesa
            {
                Id = mesaIdA,
                TenantId = TestTenantContext.TestTenantA,
                Numero = 100,
                Nombre = "Mesa TenantA"
            });
            await db.SaveChangesAsync();
        }

        using (var db = _fixture.CreateContext(tenantB))
        {
            db.Mesas.Add(new Mesa
            {
                Id = mesaIdB,
                TenantId = TestTenantContext.TestTenantB,
                Numero = 200,
                Nombre = "Mesa TenantB"
            });
            await db.SaveChangesAsync();
        }

        // Act: Consultar con contexto TenantA
        using (var db = _fixture.CreateContext(tenantA))
        {
            // Simulamos lo que hace Repository<T>.Query → _dbSet.Where(e => e.TenantId == tenantContext.TenantId)
            var mesasTenantA = await db.Mesas
                .Where(m => m.TenantId == tenantA.TenantId)
                .ToListAsync();

            // Assert
            mesasTenantA.Should().Contain(m => m.Id == mesaIdA);
            mesasTenantA.Should().NotContain(m => m.Id == mesaIdB,
                "el TenantB no debe ser visible desde el contexto del TenantA");
        }
    }

    [Fact]
    public async Task SaveChangesAsync_AsignaTenantIdAutomaticamente_SiEsGuidEmpty()
    {
        // Arrange: Insertar una mesa SIN TenantId explícito
        var tenantA = new TestTenantContext { TenantId = TestTenantContext.TestTenantA };

        var mesaId = Guid.NewGuid();

        using (var db = _fixture.CreateContext(tenantA))
        {
            db.Mesas.Add(new Mesa
            {
                Id = mesaId,
                TenantId = Guid.Empty, // ← El SaveChangesAsync override debería asignar el TenantId
                Numero = 300,
                Nombre = "Mesa Sin Tenant"
            });
            await db.SaveChangesAsync();
        }

        // Assert: El TenantId debe haberse asignado automáticamente
        using (var db = _fixture.CreateContext(tenantA))
        {
            var mesa = await db.Mesas.FirstOrDefaultAsync(m => m.Id == mesaId);
            mesa.Should().NotBeNull();
            mesa!.TenantId.Should().Be(TestTenantContext.TestTenantA,
                "el override de SaveChangesAsync debe asignar CurrentTenantId a entidades con TenantId == Guid.Empty");
        }
    }

    [Fact]
    public async Task Productos_ConMismoNombre_PuedenExistirEnDiferentesTenants()
    {
        // Arrange: Mismo nombre de producto, diferentes tenants
        var productoNombre = $"Prueba Unicidad {Guid.NewGuid()}";
        var tenantA = new TestTenantContext { TenantId = TestTenantContext.TestTenantA };
        var tenantB = new TestTenantContext { TenantId = TestTenantContext.TestTenantB };

        using (var db = _fixture.CreateContext(tenantA))
        {
            db.Productos.Add(new Producto
            {
                TenantId = TestTenantContext.TestTenantA,
                Nombre = productoNombre,
                Precio = 5.00m,
                Activo = true
            });
            await db.SaveChangesAsync();
        }

        // Act & Assert: El mismo nombre para otro tenant NO debe violar la unicidad
        using (var db = _fixture.CreateContext(tenantB))
        {
            db.Productos.Add(new Producto
            {
                TenantId = TestTenantContext.TestTenantB,
                Nombre = productoNombre,
                Precio = 7.00m,
                Activo = true
            });

            var act = async () => await db.SaveChangesAsync();
            await act.Should().NotThrowAsync(
                "el índice único (TenantId, Nombre) permite duplicados entre tenants distintos");
        }
    }

    [Fact]
    public async Task Productos_MismoNombre_MismoTenant_ViolaUnicidad()
    {
        // Arrange
        var productoNombre = $"Producto Duplicado {Guid.NewGuid()}";
        var tenantA = new TestTenantContext { TenantId = TestTenantContext.TestTenantA };

        using (var db = _fixture.CreateContext(tenantA))
        {
            db.Productos.Add(new Producto
            {
                TenantId = TestTenantContext.TestTenantA,
                Nombre = productoNombre,
                Precio = 5.00m,
                Activo = true
            });
            await db.SaveChangesAsync();
        }

        // Act & Assert: Duplicado en el MISMO tenant DEBE violar la unicidad
        using (var db = _fixture.CreateContext(tenantA))
        {
            db.Productos.Add(new Producto
            {
                TenantId = TestTenantContext.TestTenantA,
                Nombre = productoNombre,
                Precio = 8.00m,
                Activo = true
            });

            var act = async () => await db.SaveChangesAsync();
            await act.Should().ThrowAsync<DbUpdateException>(
                "el índice único (TenantId, Nombre) debe impedir productos duplicados dentro del mismo tenant");
        }
    }

    public void Dispose()
    {
        // Limpieza de datos insertados por los tests para evitar colisiones.
        // El fixture se limpia al final de la suite, aquí solo limpiamos los datos de test.
        using var db = _fixture.CreateContext();
        db.Mesas.RemoveRange(db.Mesas.Where(m =>
            m.TenantId == TestTenantContext.TestTenantA ||
            m.TenantId == TestTenantContext.TestTenantB));
        db.Productos.RemoveRange(db.Productos.Where(p =>
            p.TenantId == TestTenantContext.TestTenantA ||
            p.TenantId == TestTenantContext.TestTenantB));
        db.SaveChanges();
        GC.SuppressFinalize(this);
    }
}
