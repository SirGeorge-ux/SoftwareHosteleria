using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Infrastructure.Tenant;

public class TenantContext : ITenantContext
{
    public Guid TenantId { get; set; }
    public LicenseType LicenseType { get; set; }
    public bool IsOperationalActive { get; set; } = true;
}
