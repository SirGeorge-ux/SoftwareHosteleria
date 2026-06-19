namespace SoftwareHosteleria.Application.DTOs;

/// <summary>
/// DTO de lectura del perfil fiscal del establecimiento.
/// </summary>
public record BusinessProfileDto(
    Guid Id,
    string RazonSocial,
    string CifNif,
    string DireccionFiscal,
    string CodigoPostal,
    string Ciudad,
    string Provincia,
    string Pais,
    string SerieFactura,
    string SerieFacturaSimplificada,
    decimal IvaPorDefecto
);

/// <summary>
/// Request para crear o actualizar el perfil fiscal del establecimiento.
/// Todos los campos son requeridos para garantizar cumplimiento VeriFactu.
/// </summary>
public record UpdateBusinessProfileRequest(
    string RazonSocial,
    string CifNif,
    string DireccionFiscal,
    string CodigoPostal,
    string Ciudad,
    string Provincia,
    string Pais,
    string SerieFactura,
    string SerieFacturaSimplificada,
    decimal IvaPorDefecto
);
