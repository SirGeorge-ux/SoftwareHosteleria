namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Interfaz base para todas las entidades multi-tenant.
/// Cada registro DEBE tener un TenantId para garantizar el aislamiento entre bares.
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
