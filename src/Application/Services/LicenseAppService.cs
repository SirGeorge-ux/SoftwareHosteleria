using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de aplicación para la gestión de licencias y horarios operativos.
/// Extraído del LicensingController para respetar la arquitectura hexagonal.
/// Opera a través de ILicenseRepository sin depender de Infrastructure.
/// </summary>
public class LicenseAppService(
    ILicenseRepository licenseRepo,
    ITenantContext tenantContext) : ILicenseService
{
    public async Task<LicenseStatusDto?> GetStatusAsync()
    {
        var license = await licenseRepo.GetWithSchedulesAsync();
        if (license == null) return null;

        return new LicenseStatusDto(
            license.Type,
            license.ContractedHours,
            license.IsActive,
            tenantContext.IsOperationalActive,
            license.Schedules.Select(s => new ScheduleDto(s.StartTime, s.EndTime))
        );
    }

    public async Task<string> UpdateScheduleAsync(List<ScheduleDto> schedules)
    {
        var license = await licenseRepo.GetWithSchedulesAsync()
            ?? throw new DomainException("No hay licencia asignada.");

        // Validar franjas horarias
        double totalHours = 0;
        foreach (var s in schedules)
        {
            if (s.EndTime <= s.StartTime)
                throw new DomainException("El fin debe ser mayor al inicio.");

            totalHours += (s.EndTime - s.StartTime).TotalHours;
        }

        if (totalHours > license.ContractedHours)
            throw new DomainException(
                $"Las franjas suman {totalHours}h, pero solo tienes contratadas {license.ContractedHours}h.");

        // Reemplazar horarios
        await licenseRepo.RemoveSchedulesAsync(license.Schedules);

        foreach (var s in schedules)
        {
            await licenseRepo.AddScheduleAsync(new OperationalSchedule
            {
                Id = Guid.NewGuid(),
                TenantId = tenantContext.TenantId,
                DeviceLicenseId = license.Id,
                StartTime = s.StartTime,
                EndTime = s.EndTime
            });
        }

        await licenseRepo.SaveChangesAsync();
        return "Horario actualizado correctamente.";
    }

    public async Task<string> AssignHoursRemoteAsync(AssignHoursRequest request)
    {
        // Operación cross-tenant: IgnoreQueryFilters en el repositorio
        var license = await licenseRepo.GetByTenantIdCrossTenantAsync(request.TenantId);

        if (license == null)
        {
            license = new DeviceLicense
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                Type = request.LicenseType,
                ContractedHours = request.ContractedHours,
                IsActive = true
            };
            await licenseRepo.AddAsync(license);
        }
        else
        {
            license.ContractedHours = request.ContractedHours;
            license.Type = request.LicenseType;
            license.IsActive = true;
            license.UpdatedAt = DateTime.UtcNow;
        }

        await licenseRepo.SaveChangesAsync();
        return "Bolsa de horas asignada correctamente.";
    }
}
