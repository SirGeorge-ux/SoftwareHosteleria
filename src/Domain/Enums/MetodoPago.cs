namespace SoftwareHosteleria.Domain.Enums;

/// <summary>
/// Métodos de pago soportados.
/// En Ghost Mode solo se permite Efectivo.
/// </summary>
public enum MetodoPago
{
    Efectivo = 0,
    Tarjeta = 1,
    Mixto = 2
}
