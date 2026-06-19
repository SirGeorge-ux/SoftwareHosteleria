using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class LicenseRepository(ApplicationDbContext context, ITenantContext tenantContext)
    : Repository<DeviceLicense>(context, tenantContext), ILicenseRepository
{
    public async Task<DeviceLicense?> GetWithSchedulesAsync()
    {
        return await Query
            .Include(l => l.Schedules)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Operación cross-tenant: IgnoreQueryFilters para que el admin pueda
    /// asignar horas a cualquier tenant desde el servidor central.
    /// </summary>
    public async Task<DeviceLicense?> GetByTenantIdCrossTenantAsync(Guid tenantId)
    {
        return await _context.DeviceLicenses
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.TenantId == tenantId);
    }

    public Task RemoveSchedulesAsync(ICollection<OperationalSchedule> schedules)
    {
        _context.OperationalSchedules.RemoveRange(schedules);
        return Task.CompletedTask;
    }

    public Task AddScheduleAsync(OperationalSchedule schedule)
    {
        _context.OperationalSchedules.Add(schedule);
        return Task.CompletedTask;
    }
}
