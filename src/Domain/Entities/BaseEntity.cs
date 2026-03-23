namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Entidad base con propiedades comunes a todas las entidades del sistema.
/// </summary>
public abstract class BaseEntity : ITenantEntity
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
