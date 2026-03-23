using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LicensingController : ControllerBase
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ITenantContext _tenantContext;

    public LicensingController(ApplicationDbContext dbContext, ITenantContext tenantContext)
    {
        _dbContext = dbContext;
        _tenantContext = tenantContext;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetStatus()
    {
        var license = await _dbContext.DeviceLicenses
            .Include(l => l.Schedules)
            .FirstOrDefaultAsync(l => l.TenantId == _tenantContext.TenantId);
        
        if (license == null)
            return NotFound(new { error = "Licencia no encontrada para este establecimiento." });

        return Ok(new
        {
            license.Type,
            license.ContractedHours,
            license.IsActive,
            IsOperationalActive = _tenantContext.IsOperationalActive,
            Schedules = license.Schedules.Select(s => new { s.StartTime, s.EndTime })
        });
    }

    [HttpPost("schedule")]
    public async Task<IActionResult> UpdateSchedule([FromBody] List<ScheduleDto> newSchedules)
    {
        var license = await _dbContext.DeviceLicenses
            .Include(l => l.Schedules)
            .FirstOrDefaultAsync(l => l.TenantId == _tenantContext.TenantId);

        if (license == null)
            return BadRequest(new { error = "No hay licencia asignada." });

        // Calculate total hours
        double totalHours = 0;
        foreach(var s in newSchedules)
        {
            if (s.EndTime <= s.StartTime) 
                return BadRequest(new { error = "El fin debe ser mayor al inicio." });
                
            totalHours += (s.EndTime - s.StartTime).TotalHours;
        }

        if (totalHours > license.ContractedHours)
            return BadRequest(new { error = $"Las franjas suman {totalHours}h, pero solo tienes contratadas {license.ContractedHours}h." });

        // Remove old schedules
        _dbContext.OperationalSchedules.RemoveRange(license.Schedules);
        
        // Add new schedules
        foreach(var s in newSchedules)
        {
            _dbContext.OperationalSchedules.Add(new OperationalSchedule
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId,
                DeviceLicenseId = license.Id,
                StartTime = s.StartTime,
                EndTime = s.EndTime
            });
        }

        await _dbContext.SaveChangesAsync();

        return Ok(new { message = "Horario actualizado correctamente." });
    }

    // Endpoint remoto para el servidor central (protegido por un token simple en la vida real)
    [HttpPost("remote/assign-hours")]
    public async Task<IActionResult> AssignHoursRemote([FromBody] AssignHoursDto request, [FromHeader(Name = "X-Central-Token")] string token)
    {
        if (token != "admin-secret-123")
            return Unauthorized(new { error = "Token central inválido." });

        var license = await _dbContext.DeviceLicenses
            .FirstOrDefaultAsync(l => l.TenantId == request.TenantId);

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
            _dbContext.DeviceLicenses.Add(license);
        }
        else
        {
            license.ContractedHours = request.ContractedHours;
            license.Type = request.LicenseType;
            license.IsActive = true;
            license.UpdatedAt = DateTime.UtcNow;
            _dbContext.DeviceLicenses.Update(license);
        }

        await _dbContext.SaveChangesAsync();
        return Ok(new { message = "Bolsa de horas asignada correctamente." });
    }
}

public class ScheduleDto
{
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
}

public class AssignHoursDto
{
    public Guid TenantId { get; set; }
    public int ContractedHours { get; set; }
    public LicenseType LicenseType { get; set; }
}
