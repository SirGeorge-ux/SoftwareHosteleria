using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.DTOs;

public record ComandaDto(
    Guid Id,
    int NumeroMesa,
    string? NombreCamarero,
    EstadoComanda Estado,
    DateTime HoraEnvio,
    double MinutosTranscurridos,
    string? Notas,
    List<ComandaLineaDto> Lineas
);

public record ComandaLineaDto(
    Guid Id,
    string NombreProducto,
    int Cantidad,
    string? Notas,
    bool Eliminada,
    string? MotivoEliminacion
);

public record EnviarComandaRequest(
    Guid MesaId,
    string? Notas
);
