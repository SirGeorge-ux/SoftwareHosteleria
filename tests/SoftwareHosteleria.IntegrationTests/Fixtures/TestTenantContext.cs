using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.IntegrationTests.Fixtures;

/// <summary>
/// Implementación controlable de ITenantContext para tests de integración.
/// Permite inyectar un TenantId específico y validar el aislamiento multi-tenant
/// sin depender del TenantMiddleware ni de headers HTTP.
/// </summary>
public class TestTenantContext : ITenantContext
{
    /// <summary>TenantId estable para todos los tests (Tenant A).</summary>
    public static readonly Guid TestTenantA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    /// <summary>TenantId secundario para validar aislamiento cross-tenant (Tenant B).</summary>
    public static readonly Guid TestTenantB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    public Guid TenantId { get; set; } = TestTenantA;
    public LicenseType LicenseType { get; set; } = LicenseType.FULL;
    public bool IsOperationalActive { get; set; } = true;
}
