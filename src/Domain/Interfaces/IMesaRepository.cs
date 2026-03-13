using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface IMesaRepository
{
    Task<Mesa?> GetByIdAsync(Guid id);
    Task<IEnumerable<Mesa>> GetByZonaAsync(string zona);
    Task AddAsync(Mesa mesa);
    Task UpdateAsync(Mesa mesa);
    Task SaveChangesAsync();
}