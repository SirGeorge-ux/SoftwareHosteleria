using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface IComandaRepository : IRepository<Comanda>
{
    Task<IReadOnlyList<Comanda>> GetByEstadoAsync(EstadoComanda estado);
    Task<IReadOnlyList<Comanda>> GetByMesaIdAsync(Guid mesaId);
    Task<IReadOnlyList<Comanda>> GetActivasConLineasAsync();
}
