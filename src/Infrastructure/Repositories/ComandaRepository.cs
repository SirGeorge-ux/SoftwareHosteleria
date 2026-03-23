using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class ComandaRepository : Repository<Comanda>, IComandaRepository
{
    public ComandaRepository(ApplicationDbContext context, ITenantContext tenantContext) 
        : base(context, tenantContext) { }

    public async Task<IReadOnlyList<Comanda>> GetByEstadoAsync(EstadoComanda estado)
    {
        return await Query
            .Where(c => c.Estado == estado)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Comanda>> GetByMesaIdAsync(Guid mesaId)
    {
        return await Query
            .Where(c => c.MesaId == mesaId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Comanda>> GetActivasConLineasAsync()
    {
        return await Query
            .Include(c => c.Lineas)
            .Where(c => c.Estado != EstadoComanda.Entregada)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();
    }
}
