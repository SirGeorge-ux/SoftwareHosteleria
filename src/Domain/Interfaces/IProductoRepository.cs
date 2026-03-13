using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface IProductoRepository
{
    Task<Producto?> GetByIdAsync(Guid id);
    Task<IEnumerable<Producto>> GetAllAsync();
}