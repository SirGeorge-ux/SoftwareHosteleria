using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.Interfaces;

/// <summary>
/// Proporciona el contexto del tenant actual (inyectado por el middleware).
/// </summary>
public interface ITenantContext
{
    Guid TenantId { get; set; }
    LicenseType LicenseType { get; set; }

    /// <summary>
    /// Indicates if the current time falls within the client's configured operational schedule
    /// and their contracted hours bag is valid.
    /// </summary>
    bool IsOperationalActive { get; set; }
}
