namespace SoftwareHosteleria.Domain.Enums;

/// <summary>
/// Tipo de licencia SaaS contratada por el Establecimiento.
/// Determina el acceso a ciertos módulos. Las franjas son meramente analíticas.
/// </summary>
public enum LicenseType
{
    /// <summary>Gestión de barra y copas. Analítica orientada a Tardeo/Noche.</summary>
    PUB = 0,

    /// <summary>Gestión de sala y cocina. Analítica orientada a Dia/Tardeo.</summary>
    RESTAURANT = 1,

    /// <summary>Gestión integral sin restricciones de módulos.</summary>
    FULL = 2
}
