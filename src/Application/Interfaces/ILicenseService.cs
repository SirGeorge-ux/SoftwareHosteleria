using SoftwareHosteleria.Application.DTOs;

namespace SoftwareHosteleria.Application.Interfaces;

/// <summary>
/// Contrato para el servicio de gestión de licencias.
/// Encapsula la lógica de negocio de licencias que antes vivía en el controlador.
/// </summary>
public interface ILicenseService
{
    Task<LicenseStatusDto?> GetStatusAsync();
    Task<string> UpdateScheduleAsync(List<ScheduleDto> schedules);

    /// <summary>
    /// Operación administrativa cross-tenant. Requiere IgnoreQueryFilters.
    /// </summary>
    Task<string> AssignHoursRemoteAsync(AssignHoursRequest request);
}
