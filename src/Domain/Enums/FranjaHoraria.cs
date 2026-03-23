namespace SoftwareHosteleria.Domain.Enums;

/// <summary>
/// Franjas horarias que determinan el catálogo disponible según la licencia.
/// PUB: solo Tardeo y Noche. RESTAURANT: solo Dia y Tardeo. FULL: todas.
/// </summary>
public enum FranjaHoraria
{
    Dia = 0,
    Tardeo = 1,
    Noche = 2
}
