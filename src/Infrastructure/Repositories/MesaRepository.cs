using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class MesaRepository : Repository<Mesa>, IMesaRepository
{
    public MesaRepository(ApplicationDbContext context, ITenantContext tenantContext) 
        : base(context, tenantContext) { }

    public async Task<Mesa?> GetByNumeroAsync(int numero)
    {
        return await Query
            .Include(m => m.Empleado)
            .FirstOrDefaultAsync(m => m.Numero == numero);
    }

    public async Task<IReadOnlyList<Mesa>> GetByEstadoAsync(EstadoMesa estado)
    {
        return await Query
            .Include(m => m.Empleado)
            .Where(m => m.Estado == estado)
            .OrderBy(m => m.Numero)
            .ToListAsync();
    }

    public async Task<Mesa?> GetWithItemsAsync(Guid id)
    {
        return await Query
            .Include(m => m.Items)
            .Include(m => m.Empleado)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<IReadOnlyList<Mesa>> GetAllWithItemsAsync()
    {
        return await Query
            .Include(m => m.Items)
            .Include(m => m.Empleado)
            .OrderBy(m => m.Numero)
            .ToListAsync();
    }
}
