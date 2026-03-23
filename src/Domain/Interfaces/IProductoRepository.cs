using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface IProductoRepository : IRepository<Producto>
{
    Task<IReadOnlyList<Producto>> GetByCategoriaAsync(Guid categoriaId);
    Task<IReadOnlyList<Producto>> GetByFranjaAsync(FranjaHoraria franja);
    Task<IReadOnlyList<Producto>> GetActivosConCategoriaAsync();
    Task<Producto?> GetByCodigoCortoAsync(string codigoCorto);
}
