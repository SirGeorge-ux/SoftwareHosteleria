using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Ticket/Factura generado al cerrar una mesa.
/// Implementa encadenamiento de hashes para cumplimiento VeriFactu.
/// </summary>
public class Ticket : BaseEntity
{
    /// <summary>Número correlativo del ticket dentro del tenant (requerido por VeriFactu).</summary>
    public long NumeroCorrelativo { get; set; }

    public Guid MesaId { get; set; }
    public int NumeroMesa { get; set; }

    /// <summary>Total del ticket.</summary>
    public decimal Total { get; set; }

    /// <summary>IVA total aplicado.</summary>
    public decimal TotalIVA { get; set; }

    /// <summary>Base imponible.</summary>
    public decimal BaseImponible { get; set; }

    public MetodoPago MetodoPago { get; set; }

    /// <summary>Hash del ticket anterior para encadenamiento VeriFactu.</summary>
    public string? HashAnterior { get; set; }

    /// <summary>Hash del ticket actual (SHA-256 de HashAnterior + datos del ticket).</summary>
    public string HashActual { get; set; } = string.Empty;

    /// <summary>Datos codificados en el QR de facturación.</summary>
    public string? CodigoQR { get; set; }

    /// <summary>Si el ticket ha sido anulado.</summary>
    public bool Anulado { get; set; }

    /// <summary>Motivo de anulación si aplica.</summary>
    public string? MotivoAnulacion { get; set; }

    public DateTime FechaEmision { get; set; } = DateTime.UtcNow;

    /// <summary>Id del empleado que emitió el ticket.</summary>
    public Guid? EmpleadoId { get; set; }

    // ── Snapshot Fiscal (estampado del BusinessProfile vigente) ─────

    /// <summary>Razón Social del emisor estampada en el momento de la facturación.</summary>
    public string? RazonSocialEmisor { get; set; }

    /// <summary>CIF/NIF del emisor estampado en el momento de la facturación.</summary>
    public string? CifNifEmisor { get; set; }

    /// <summary>Dirección fiscal del emisor estampada en el momento de la facturación.</summary>
    public string? DireccionFiscalEmisor { get; set; }

    /// <summary>Serie de factura utilizada (ej: "F2026-" o "FS2026-").</summary>
    public string? SerieFactura { get; set; }

    /// <summary>
    /// Número de factura completo formateado (ej: "F2026-00042").
    /// Concatenación de SerieFactura + NumeroCorrelativo con padding.
    /// </summary>
    /// <remarks>
    /// TODO: Soporte de series diferenciadas por tipo de factura.
    /// Para implementar series independientes (completa vs simplificada):
    /// 1. Añadir un enum `TipoFactura { Completa, Simplificada }` al Ticket.
    /// 2. Mantener numeración correlativa independiente por serie en ITicketRepository:
    ///    `GetSiguienteNumeroCorrelativoAsync(string serie)`.
    /// 3. Usar `SerieFactura` para facturas completas (>400€) y
    ///    `SerieFacturaSimplificada` para tickets (<=400€).
    /// 4. El BillingService decide la serie basándose en el importe total.
    /// </remarks>
    public string NumeroFacturaCompleto { get; set; } = string.Empty;

    // Navegación
    public Mesa Mesa { get; set; } = null!;
    public Empleado? Empleado { get; set; }
    public ICollection<TicketLinea> Lineas { get; set; } = new List<TicketLinea>();
}
