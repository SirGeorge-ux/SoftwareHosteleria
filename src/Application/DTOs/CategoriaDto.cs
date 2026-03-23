using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record CategoriaDto(
    Guid Id,
    string Nombre,
    string ColorHex,
    int Orden,
    FranjaHoraria? FranjaDisponible,
    bool Activa
);

public record CategoriaConProductosDto(
    Guid Id,
    string Nombre,
    string ColorHex,
    int Orden,
    List<ProductoDto> Productos
);
