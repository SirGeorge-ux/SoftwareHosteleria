using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

/// <summary>
/// Repositorio genérico base para entidades multi-tenant.
/// Todas las consultas DEBEN filtrarse por TenantId.
/// </summary>
public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<T>> GetAllAsync();
    Task<T> AddAsync(T entity);
    Task UpdateAsync(T entity);
    Task DeleteAsync(Guid id);
    Task SaveChangesAsync();
}
