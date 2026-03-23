using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface IMesaRepository : IRepository<Mesa>
{
    Task<Mesa?> GetByNumeroAsync(int numero);
    Task<IReadOnlyList<Mesa>> GetByEstadoAsync(EstadoMesa estado);
    Task<Mesa?> GetWithItemsAsync(Guid id);
    Task<IReadOnlyList<Mesa>> GetAllWithItemsAsync();
}
