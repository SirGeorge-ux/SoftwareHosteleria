using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface ITicketRepository : IRepository<Ticket>
{
    Task<Ticket?> GetUltimoTicketAsync();
    Task<long> GetSiguienteNumeroCorrelativoAsync();
    Task<IReadOnlyList<Ticket>> GetByMesaIdAsync(Guid mesaId);
    Task<IReadOnlyList<Ticket>> GetByRangoFechasAsync(DateTime desde, DateTime hasta);
}
