using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record ProductoDto(
    Guid Id,
    string Nombre,
    decimal Precio,
    FranjaHoraria? FranjaDisponible,
    int Orden,
    bool Activo,
    string? CodigoCorto,
    Guid CategoriaId,
    string? CategoriaNombre
);
