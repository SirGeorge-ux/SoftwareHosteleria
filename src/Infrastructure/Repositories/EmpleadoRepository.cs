using Microsoft.EntityFrameworkCore;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;
using SoftwareHosteleria.Infrastructure.Persistence;

namespace SoftwareHosteleria.Infrastructure.Repositories;

public class EmpleadoRepository(ApplicationDbContext context, ITenantContext tenantContext)
    : Repository<Empleado>(context, tenantContext), IEmpleadoRepository
{
    public async Task<bool> ValidateGestorPinAsync(string pin)
    {
        // Validar que existe un empleado con rol Gerente, activo y con el PIN proporcionado
        return await Query
            .Where(e => e.Activo && e.Rol == "Gerente" && e.Pin == pin)
            .AnyAsync();
    }
}
