using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Application.Interfaces;

/// <summary>
/// Servicio de facturación legal (Stream A).
/// Genera tickets con numeración correlativa, encadenamiento de hashes
/// y estampado del perfil fiscal del BusinessProfile vigente.
/// 
/// IMPORTANTE: Este servicio JAMÁS debe ser inyectado en SystemDiagnosticService (Stream B).
/// La separación de flujos es un requisito de seguridad inmutable.
/// </summary>
public interface IBillingService
{
    /// <summary>
    /// Genera un ticket/factura legal completo para una mesa.
    /// Incluye: numeración correlativa, encadenamiento de hashes, estampado fiscal y QR.
    /// </summary>
    /// <param name="mesa">Mesa con items cargados (.Include Items).</param>
    /// <param name="metodoPago">Método de pago seleccionado.</param>
    /// <param name="empleadoId">Id del empleado que factura (opcional).</param>
    /// <returns>Ticket persistido con hash y datos fiscales estampados.</returns>
    Task<Ticket> GenerateInvoiceAsync(Mesa mesa, MetodoPago metodoPago, Guid? empleadoId);
}
