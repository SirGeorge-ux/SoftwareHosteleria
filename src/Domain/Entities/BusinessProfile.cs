using System.Text.RegularExpressions;
using SoftwareHosteleria.Domain.Exceptions;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Perfil fiscal del establecimiento, vinculado 1:1 al TenantId.
/// Contiene los datos de identidad fiscal requeridos por la normativa VeriFactu
/// para el estampado legal en cada factura/ticket del Stream A.
/// </summary>
public class BusinessProfile : BaseEntity
{
    // ── Identidad Fiscal ─────────────────────────────────────

    /// <summary>Razón Social del establecimiento (nombre fiscal completo).</summary>
    public string RazonSocial { get; set; } = string.Empty;

    /// <summary>CIF/NIF del titular fiscal. Validado con regex de formato español.</summary>
    public string CifNif { get; set; } = string.Empty;

    /// <summary>Dirección fiscal completa del establecimiento.</summary>
    public string DireccionFiscal { get; set; } = string.Empty;

    /// <summary>Código Postal.</summary>
    public string CodigoPostal { get; set; } = string.Empty;

    /// <summary>Ciudad del establecimiento.</summary>
    public string Ciudad { get; set; } = string.Empty;

    /// <summary>Provincia del establecimiento.</summary>
    public string Provincia { get; set; } = string.Empty;

    /// <summary>País del establecimiento.</summary>
    public string Pais { get; set; } = "España";

    // ── Configuración de Facturación ────────────────────────

    /// <summary>
    /// Serie de factura completa, ej: "F2026-".
    /// Se concatena con el NumeroCorrelativo para formar el número de factura.
    /// </summary>
    public string SerieFactura { get; set; } = "F2026-";

    /// <summary>
    /// Serie de factura simplificada (tickets bajo 400€), ej: "FS2026-".
    /// </summary>
    public string SerieFacturaSimplificada { get; set; } = "FS2026-";

    /// <summary>
    /// IVA por defecto del establecimiento (en porcentaje).
    /// En hostelería española el estándar es 10% (IVA reducido).
    /// Se aplica a productos que no tengan un IVA específico asignado.
    /// </summary>
    /// <remarks>
    /// TODO: Soporte multi-tipo IVA por producto.
    /// Para implementar IVA diferenciado por producto (4% pan/leche, 10% alimentación,
    /// 21% alcohol/refrescos), se debería:
    /// 1. Añadir una propiedad `decimal? PorcentajeIVA` en la entidad `Producto`.
    /// 2. Modificar `TicketLinea.PorcentajeIVA` para que se tome del producto si existe,
    ///    o del `BusinessProfile.IvaPorDefecto` como fallback.
    /// 3. Calcular el desglose de IVA por tipo en el `BillingService`:
    ///    - BaseImponible4, CuotaIVA4 (superreducido)
    ///    - BaseImponible10, CuotaIVA10 (reducido)
    ///    - BaseImponible21, CuotaIVA21 (general)
    /// 4. Agregar las columnas de desglose al Ticket para cumplir requisitos VeriFactu.
    /// </remarks>
    public decimal IvaPorDefecto { get; set; } = 10m;

    // ── Validación de Dominio ───────────────────────────────

    /// <summary>
    /// Regex para validar CIF/NIF/NIE español:
    /// - NIF: 8 dígitos + letra (12345678Z)
    /// - CIF: letra + 7 dígitos + dígito/letra (A12345678, B1234567J)
    /// - NIE: X/Y/Z + 7 dígitos + letra (X1234567L)
    /// </summary>
    private static readonly Regex CifNifRegex = new(
        @"^([0-9]{8}[A-Z]|[ABCDEFGHJKLMNPQRSUVW][0-9]{7}[0-9A-J]|[XYZ][0-9]{7}[A-Z])$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <summary>
    /// Valida que el CIF/NIF tenga formato español correcto.
    /// Lanza DomainException si el formato es inválido.
    /// </summary>
    public void ValidateCifNif()
    {
        if (string.IsNullOrWhiteSpace(CifNif))
            throw new DomainException("El CIF/NIF es obligatorio para el perfil fiscal.");

        var cleaned = CifNif.Trim().ToUpperInvariant().Replace("-", "").Replace(" ", "");

        if (!CifNifRegex.IsMatch(cleaned))
            throw new DomainException(
                $"El CIF/NIF '{CifNif}' no tiene un formato válido. " +
                "Formatos aceptados: NIF (12345678Z), CIF (A12345678), NIE (X1234567L).");

        CifNif = cleaned;
    }

    /// <summary>
    /// Valida que todos los campos fiscales obligatorios estén presentes.
    /// </summary>
    public void ValidateRequiredFields()
    {
        ValidateCifNif();

        if (string.IsNullOrWhiteSpace(RazonSocial))
            throw new DomainException("La Razón Social es obligatoria.");

        if (string.IsNullOrWhiteSpace(DireccionFiscal))
            throw new DomainException("La Dirección Fiscal es obligatoria.");

        if (string.IsNullOrWhiteSpace(CodigoPostal))
            throw new DomainException("El Código Postal es obligatorio.");

        if (string.IsNullOrWhiteSpace(Ciudad))
            throw new DomainException("La Ciudad es obligatoria.");

        if (string.IsNullOrWhiteSpace(Provincia))
            throw new DomainException("La Provincia es obligatoria.");

        if (string.IsNullOrWhiteSpace(SerieFactura))
            throw new DomainException("La Serie de Factura es obligatoria.");

        if (string.IsNullOrWhiteSpace(SerieFacturaSimplificada))
            throw new DomainException("La Serie de Factura Simplificada es obligatoria.");

        if (IvaPorDefecto < 0 || IvaPorDefecto > 100)
            throw new DomainException("El IVA por defecto debe estar entre 0 y 100.");
    }
}
