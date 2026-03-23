using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

public interface ICategoriaRepository : IRepository<Categoria>
{
    Task<IReadOnlyList<Categoria>> GetActivasOrdenadosAsync();
    Task<IReadOnlyList<Categoria>> GetConProductosAsync();
}
