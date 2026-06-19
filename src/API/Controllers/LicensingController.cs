using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Exceptions;

namespace SoftwareHosteleria.API.Controllers;

/// <summary>
/// Controlador thin para gestión de licencias.
/// Toda la lógica de negocio vive en ILicenseService (DEV-01 FIX).
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class LicensingController(ILicenseService licenseService) : ControllerBase
{
    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var status = await licenseService.GetStatusAsync();
        if (status == null)
            return NotFound(new { error = "Licencia no encontrada para este establecimiento." });

        return Ok(status);
    }

    [HttpPost("schedule")]
    public async Task<IActionResult> UpdateSchedule([FromBody] List<ScheduleDto> newSchedules)
    {
        try
        {
            var message = await licenseService.UpdateScheduleAsync(newSchedules);
            return Ok(new { message });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Endpoint administrativo cross-tenant para asignar horas desde el servidor central.
    /// </summary>
    [HttpPost("remote/assign-hours")]
    public async Task<IActionResult> AssignHoursRemote(
        [FromBody] AssignHoursRequest request,
        [FromHeader(Name = "X-Central-Token")] string token)
    {
        if (token != "admin-secret-123")
            return Unauthorized(new { error = "Token central inválido." });

        var message = await licenseService.AssignHoursRemoteAsync(request);
        return Ok(new { message });
    }
}
