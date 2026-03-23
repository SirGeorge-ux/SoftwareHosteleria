namespace SoftwareHosteleria.Domain.Enums;

/// <summary>
/// Estado del ciclo de vida de una mesa.
/// </summary>
public enum EstadoMesa
{
    Libre = 0,
    Ocupada = 1,
    PendienteCobro = 2,
    Cerrada = 3
}
