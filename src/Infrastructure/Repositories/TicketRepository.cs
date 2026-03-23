using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class TicketRepository : Repository<Ticket>, ITicketRepository
{
    public TicketRepository(ApplicationDbContext context, ITenantContext tenantContext) 
        : base(context, tenantContext) { }

    public async Task<Ticket?> GetUltimoTicketAsync()
    {
        return await Query
            .OrderByDescending(t => t.NumeroCorrelativo)
            .FirstOrDefaultAsync();
    }

    public async Task<long> GetSiguienteNumeroCorrelativoAsync()
    {
        var ultimo = await GetUltimoTicketAsync();
        return (ultimo?.NumeroCorrelativo ?? 0) + 1;
    }

    public async Task<IReadOnlyList<Ticket>> GetByMesaIdAsync(Guid mesaId)
    {
        return await Query
            .Where(t => t.MesaId == mesaId)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Ticket>> GetByRangoFechasAsync(DateTime desde, DateTime hasta)
    {
        return await Query
            .Where(t => t.CreatedAt >= desde && t.CreatedAt <= hasta)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }
}
