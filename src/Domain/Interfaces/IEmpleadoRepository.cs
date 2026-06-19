using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Domain.Interfaces;

/// <summary>
/// Repositorio para consultas de empleados.
/// Necesario para validar credenciales de acceso especial.
/// </summary>
public interface IEmpleadoRepository : IRepository<Empleado>
{
    /// <summary>
    /// Verifica si existe un empleado con rol de gestor y el PIN proporcionado.
    /// </summary>
    Task<bool> ValidateGestorPinAsync(string pin);
}
