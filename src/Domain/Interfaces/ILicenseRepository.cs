using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Interfaces;

/// <summary>
/// Repositorio especializado para operaciones de licencias.
/// Incluye operaciones cross-tenant requeridas por la administración central.
/// </summary>
public interface ILicenseRepository : IRepository<DeviceLicense>
{
    Task<DeviceLicense?> GetWithSchedulesAsync();
    Task<DeviceLicense?> GetByTenantIdCrossTenantAsync(Guid tenantId);
    Task RemoveSchedulesAsync(ICollection<OperationalSchedule> schedules);
    Task AddScheduleAsync(OperationalSchedule schedule);
}
