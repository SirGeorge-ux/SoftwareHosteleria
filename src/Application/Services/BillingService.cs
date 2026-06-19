using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de facturación legal (Stream A — VeriFactu).
/// Responsabilidades:
/// 1. Numeración correlativa sin saltos por TenantId.
/// 2. Encadenamiento de hashes (ticket anterior → ticket actual).
/// 3. Estampado fiscal del BusinessProfile vigente.
/// 4. Generación de código QR con URL de cotejo.
/// 5. Cálculo de IVA con el tipo por defecto del establecimiento.
///
/// ⚠️ NUNCA inyectar en SystemDiagnosticService — separación total de flujos A/B.
/// </summary>
public class BillingService(
    ITicketRepository ticketRepo,
    IBusinessProfileRepository businessProfileRepo,
    ILegalService legalService,
    ITenantContext tenantContext) : IBillingService
{
    public async Task<Ticket> GenerateInvoiceAsync(Mesa mesa, MetodoPago metodoPago, Guid? empleadoId)
    {
        // ── 1. Obtener perfil fiscal vigente ────────────────────────
        var profile = await businessProfileRepo.GetByTenantAsync();

        // El perfil fiscal es requerido para facturación legal
        if (profile == null)
            throw new DomainException(
                "No se puede facturar sin un perfil fiscal configurado. " +
                "Configure los datos del establecimiento en /configuracion.");

        // ── 2. Numeración correlativa sin saltos ────────────────────
        var numeroCorrelativo = await ticketRepo.GetSiguienteNumeroCorrelativoAsync();
        var fecha = DateTime.UtcNow;

        // Componer número de factura completo: Serie + correlativo con padding
        var serieFactura = profile.SerieFactura;
        var numeroFacturaCompleto = $"{serieFactura}{numeroCorrelativo:D5}";

        // ── 3. Cálculo fiscal ───────────────────────────────────────
        var total = mesa.Items.Sum(i => i.Subtotal);
        var ivaPorDefecto = profile.IvaPorDefecto;
        var baseImponible = Math.Round(total / (1 + ivaPorDefecto / 100m), 2);
        var totalIVA = total - baseImponible;

        // ── 4. Encadenamiento de hashes (Ley Antifraude) ────────────
        var hashAnterior = await legalService.GetLastTicketHashAsync(tenantContext.TenantId.ToString());
        var hashActual = await legalService.GenerateTicketHashAsync(
            profile.CifNif, serieFactura, numeroCorrelativo, total, hashAnterior, fecha);

        // ── 5. Generación de QR de cotejo ───────────────────────────
        var codigoQR = GenerateVerifactuQR(profile, numeroFacturaCompleto, fecha, total, hashActual);

        // ── 6. Construcción del Ticket con estampado fiscal ─────────
        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            TenantId = tenantContext.TenantId,
            MesaId = mesa.Id,
            NumeroMesa = mesa.Numero,
            NumeroCorrelativo = numeroCorrelativo,
            Total = total,
            BaseImponible = baseImponible,
            TotalIVA = totalIVA,
            MetodoPago = metodoPago,
            EmpleadoId = empleadoId,
            HashAnterior = hashAnterior,
            HashActual = hashActual,
            CodigoQR = codigoQR,
            FechaEmision = fecha,

            // Snapshot fiscal inmutable del BusinessProfile vigente
            RazonSocialEmisor = profile.RazonSocial,
            CifNifEmisor = profile.CifNif,
            DireccionFiscalEmisor = $"{profile.DireccionFiscal}, {profile.CodigoPostal} {profile.Ciudad}, {profile.Provincia}",
            SerieFactura = serieFactura,
            NumeroFacturaCompleto = numeroFacturaCompleto,

            // Líneas del ticket (snapshot de los items)
            Lineas = mesa.Items.Select(i => new TicketLinea
            {
                Id = Guid.NewGuid(),
                TenantId = tenantContext.TenantId,
                NombreProducto = i.NombreProducto,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                Subtotal = i.Subtotal,
                PorcentajeIVA = ivaPorDefecto
            }).ToList()
        };

        // ── 7. Persistir ticket legal ───────────────────────────────
        await ticketRepo.AddAsync(ticket);
        await ticketRepo.SaveChangesAsync();

        return ticket;
    }

    /// <summary>
    /// Genera la URL de cotejo VeriFactu codificada como texto para un código QR.
    /// Formato: https://prext.aeat.es/wlpl/TIKE-CALC/ValidarQR?nif=NIF&numserie=SERIE&fecha=DD-MM-YYYY&importe=TOTAL
    /// </summary>
    private static string GenerateVerifactuQR(
        BusinessProfile profile, string numeroFactura, DateTime fecha, decimal total, string hash)
    {
        // URL base de cotejo AEAT (producción: https://www2.agenciatributaria.gob.es)
        // Pre-producción: https://prext.aeat.es
        var baseUrl = "https://prext.aeat.es/wlpl/TIKE-CALC/ValidarQR";
        var fechaStr = fecha.ToString("dd-MM-yyyy");
        var importeStr = total.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);

        return $"{baseUrl}?nif={profile.CifNif}" +
               $"&numserie={Uri.EscapeDataString(numeroFactura)}" +
               $"&fecha={fechaStr}" +
               $"&importe={importeStr}";
    }
}
