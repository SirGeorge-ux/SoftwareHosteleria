namespace SoftwareHosteleria.Application.DTOs;

public record TicketDto(
    Guid Id,
    long NumeroCorrelativo,
    decimal Total,
    string HashVeriFactu
);
