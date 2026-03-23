using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class CategoriaRepository : Repository<Categoria>, ICategoriaRepository
{
    public CategoriaRepository(ApplicationDbContext context, ITenantContext tenantContext) 
        : base(context, tenantContext) { }

    public async Task<IReadOnlyList<Categoria>> GetActivasOrdenadosAsync()
    {
        return await Query
            .Where(c => c.Activa)
            .OrderBy(c => c.Orden)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Categoria>> GetConProductosAsync()
    {
        return await Query
            .Include(c => c.ProductoCategorias)
                .ThenInclude(pc => pc.Producto)
            .Where(c => c.Activa)
            .OrderBy(c => c.Orden)
            .ToListAsync();
    }
}
