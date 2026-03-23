namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Empleado del establecimiento. En el flujo de datos "B" (Ghost Mode),
/// el nombre se transforma en Hash SHA-256 antes de persist
/// mediante seudonimización.
/// </summary>
public class Empleado : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Hash SHA-256 del nombre para seudonimización en el flujo B.</summary>
    public string? HashSHA256 { get; set; }

    /// <summary>PIN numérico para acceso rápido al POS.</summary>
    public string? Pin { get; set; }

    /// <summary>Si el empleado está activo.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Rol del empleado (ej: Camarero, Cocinero, Gerente).</summary>
    public string Rol { get; set; } = "Camarero";

    // Navegación
    public ICollection<Mesa> Mesas { get; set; } = new List<Mesa>();
}
