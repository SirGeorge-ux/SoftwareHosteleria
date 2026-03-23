using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Infrastructure.Persistence;
using SoftwareHosteleria.Infrastructure.Tenant;

namespace SoftwareHosteleria.API.Middleware;

/// <summary>
/// Middleware que extrae el TenantId, y consulta el DeviceLicense para validar horas operativas.
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>TenantId de desarrollo por defecto.</summary>
    private static readonly Guid DevTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var tenantContext = context.RequestServices.GetRequiredService<ITenantContext>() as TenantContext;
        if (tenantContext == null)
        {
            await _next(context);
            return;
        }

        // 1. Determinar TenantId PRIMERO
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantIdHeader) &&
            Guid.TryParse(tenantIdHeader.FirstOrDefault(), out var tenantId))
        {
            tenantContext.TenantId = tenantId;
        }
        else
        {
            tenantContext.TenantId = DevTenantId;
        }

        // 2. Resolver DbContext DESPUÉS de establecer el ID para que los filtros globales lo capten
        var dbContext = context.RequestServices.GetRequiredService<ApplicationDbContext>();

        // 3. Validar Licencia y Horario Operativo en BD
        var license = await dbContext.DeviceLicenses
            .Include(l => l.Schedules)
            .FirstOrDefaultAsync(l => l.TenantId == tenantContext.TenantId);

        if (license != null && license.IsActive)
        {
            tenantContext.LicenseType = license.Type;
            
            // Computar si estamos dentro de las franjas (Schedules)
            var now = DateTime.Now.TimeOfDay;
            if (license.Schedules.Any())
            {
                tenantContext.IsOperationalActive = license.Schedules.Any(s => now >= s.StartTime && now <= s.EndTime);
            }
            else
            {
                // Si no tiene horarios configurados todavía, por amabilidad lo permitimos, 
                // o podríamos bloquearlo. Dejémoslo activo hasta que los configure o se acaben las horas.
                tenantContext.IsOperationalActive = true;
            }
        }
        else
        {
            // Sin licencia o licencia desactivada
            tenantContext.LicenseType = LicenseType.FULL; // default
            
            // Para el MVP y desarrollo con el dev tenant, si no hay licencia creada, asumimos activo.
            // En producción un tenant sin licencia estaria false.
            tenantContext.IsOperationalActive = tenantContext.TenantId == DevTenantId;
        }

        await _next(context);
    }
}

