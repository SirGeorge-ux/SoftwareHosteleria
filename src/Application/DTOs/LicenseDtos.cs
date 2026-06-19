using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

/// <summary>
/// DTOs para el módulo de licencias.
/// </summary>
public record LicenseStatusDto(
    LicenseType Type,
    int ContractedHours,
    bool IsActive,
    bool IsOperationalActive,
    IEnumerable<ScheduleDto> Schedules
);

public record ScheduleDto(TimeSpan StartTime, TimeSpan EndTime);

public record UpdateScheduleRequest(List<ScheduleDto> Schedules);

public record AssignHoursRequest(
    Guid TenantId,
    int ContractedHours,
    LicenseType LicenseType
);
