using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

/// <summary>
/// Repositorio para la entidad BusinessProfile (Perfil Fiscal del Establecimiento).
/// Cada Tenant tiene exactamente un BusinessProfile.
/// </summary>
public interface IBusinessProfileRepository : IRepository<BusinessProfile>
{
    /// <summary>
    /// Obtiene el perfil fiscal del tenant actual.
    /// Retorna null si el tenant no ha configurado su perfil fiscal aún.
    /// </summary>
    Task<BusinessProfile?> GetByTenantAsync();
}
