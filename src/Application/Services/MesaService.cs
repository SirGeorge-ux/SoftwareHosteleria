using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de aplicación para la gestión de mesas.
/// Coordina operaciones de abrir, cerrar, añadir productos y facturar.
/// Valida restricciones de licencia antes de ejecutar acciones.
/// Delega la facturación legal al BillingService (Stream A).
/// </summary>
public class MesaService
{
    private readonly IMesaRepository _mesaRepo;
    private readonly IProductoRepository _productoRepo;
    private readonly IEmpleadoRepository _empleadoRepo;
    private readonly ITenantContext _tenantContext;
    private readonly SystemDiagnosticService _diagnosticService;
    private readonly IBillingService _billingService;
    private readonly DiagnosticSettings _settings;
    private readonly ILogger<MesaService> _logger;

    public MesaService(
        IMesaRepository mesaRepo,
        IProductoRepository productoRepo,
        IEmpleadoRepository empleadoRepo,
        ITenantContext tenantContext,
        SystemDiagnosticService diagnosticService,
        IBillingService billingService,
        IOptions<DiagnosticSettings> options,
        ILogger<MesaService> logger)
    {
        _mesaRepo = mesaRepo;
        _productoRepo = productoRepo;
        _empleadoRepo = empleadoRepo;
        _tenantContext = tenantContext;
        _diagnosticService = diagnosticService;
        _billingService = billingService;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<TicketDto?> FacturarMesaAsync(FacturarMesaRequest request)
    {
        if (!_tenantContext.IsOperationalActive)
            throw new LicenseRestrictionException("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");

        var mesa = await _mesaRepo.GetWithItemsAsync(request.MesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        // Activación de operación especial: Check de valores desde Configuración
        if (mesa.ValidateSpecialContext(_settings.TriggerComensales, _settings.TriggerCode))
        {
            // Silencio Administrativo: Tratar de validar el TERCER factor (PIN Gestor)
            // Si el PIN falta o es incorrecto, IGNORA el if y pasa al Flujo Legal de VeriFactu (ticket real)
            if (!string.IsNullOrEmpty(request.PinGestor) && await _empleadoRepo.ValidateGestorPinAsync(request.PinGestor))
            {
                try
                {
                    await _diagnosticService.ActivateDiagnosticModeAsync(mesa.Id, request.Comensales, request.CodigoComando);
                    await _diagnosticService.FinalizeDiagnosticPaymentAsync(mesa.Id);
                    return null; // Operación especial completada silenciosamente, sin ticket legal
                }
                catch (Exception ex) when (ex is not DomainException)
                {
                    // Stream B falló — loguear y notificar al caller sin corromper Stream A
                    _logger.LogError(ex,
                        "Stream B: error en flujo diagnóstico para mesa {MesaId}. " +
                        "La mesa se mantiene en su estado actual. Stream A no fue afectado.",
                        mesa.Id);
                    throw new DomainException(
                        "El procesamiento especial no pudo completarse. " +
                        "La mesa sigue abierta. Puede facturar por el flujo legal normal o reintentar.",
                        ex);
                }
            }
        }

        // ── Flujo Legal (VeriFactu) — Delegado al BillingService ────
        var ticket = await _billingService.GenerateInvoiceAsync(mesa, request.MetodoPago, null);

        // Liberar mesa tras facturación exitosa
        mesa.Liberar();
        await _mesaRepo.SaveChangesAsync();

        return new TicketDto(
            ticket.Id,
            ticket.NumeroCorrelativo,
            ticket.NumeroFacturaCompleto,
            ticket.Total,
            ticket.BaseImponible,
            ticket.TotalIVA,
            ticket.HashActual,
            ticket.RazonSocialEmisor,
            ticket.CifNifEmisor,
            ticket.CodigoQR
        );
    }


    public async Task<IReadOnlyList<MesaDto>> GetAllAsync()
    {
        var mesas = await _mesaRepo.GetAllWithItemsAsync();
        return mesas.Select(MapToDto).ToList();
    }

    public async Task<MesaDetalleDto> GetDetalleAsync(Guid mesaId)
    {
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId)
            ?? throw new DomainException($"Mesa con Id {mesaId} no encontrada.");

        return MapToDetalleDto(mesa);
    }

    public async Task<MesaDto> AbrirAsync(AbrirMesaRequest request)
    {
        if (!_tenantContext.IsOperationalActive)
            throw new LicenseRestrictionException("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");

        var mesa = await _mesaRepo.GetByNumeroAsync(request.Numero)
            ?? throw new DomainException($"Mesa {request.Numero} no encontrada.");

        mesa.Abrir(request.Comensales, request.CodigoComando, request.EmpleadoId);
        await _mesaRepo.SaveChangesAsync();

        return MapToDto(mesa);
    }

    public async Task<MesaDetalleDto> AgregarProductoAsync(AgregarProductoRequest request)
    {
        var mesa = await _mesaRepo.GetWithItemsAsync(request.MesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        if (mesa.Estado != EstadoMesa.Ocupada)
            throw new DomainException($"No se pueden añadir productos a la mesa {mesa.Numero} en estado {mesa.Estado}.");

        var producto = await _productoRepo.GetByIdAsync(request.ProductoId)
            ?? throw new DomainException("Producto no encontrado.");

        // Buscar si ya existe el mismo producto en la mesa para incrementar cantidad
        var itemExistente = mesa.Items.FirstOrDefault(i =>
            i.ProductoId == producto.Id &&
            i.EsInvitacion == request.EsInvitacion &&
            i.Notas == request.Notas);

        if (itemExistente != null)
        {
            itemExistente.Cantidad += request.Cantidad;
        }
        else
        {
            var nuevoItem = new PedidoItem
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId,
                MesaId = mesa.Id,
                ProductoId = producto.Id,
                NombreProducto = producto.Nombre,
                Cantidad = request.Cantidad,
                PrecioUnitario = request.EsInvitacion ? 0 : producto.Precio,
                EsInvitacion = request.EsInvitacion,
                Notas = request.Notas,
                HoraPedido = DateTime.UtcNow
            };
            mesa.Items.Add(nuevoItem);
        }

        // Confiar en Change Tracker, NO usar .Update()
        await _mesaRepo.SaveChangesAsync();

        return MapToDetalleDto(mesa);
    }

    public async Task<MesaDto> CerrarAsync(Guid mesaId)
    {
        var mesa = await _mesaRepo.GetByIdAsync(mesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        mesa.Cerrar();
        await _mesaRepo.SaveChangesAsync();

        return MapToDto(mesa);
    }

    public async Task LiberarAsync(Guid mesaId)
    {
        var mesa = await _mesaRepo.GetWithItemsAsync(mesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        mesa.Liberar();
        await _mesaRepo.SaveChangesAsync();
    }

    // ─── Mapeo ────────────────────────────────────────────

    private MesaDto MapToDto(Mesa mesa)
    {
        return new MesaDto(
            mesa.Id,
            mesa.Numero,
            mesa.Nombre,
            mesa.Estado,
            mesa.Comensales,
            mesa.HoraApertura,
            mesa.Empleado?.Nombre,
            mesa.Items.Sum(i => i.Subtotal),
            mesa.Items.Sum(i => i.Cantidad),
            mesa.ValidateSpecialContext(_settings.TriggerComensales, _settings.TriggerCode)
        );
    }

    private MesaDetalleDto MapToDetalleDto(Mesa mesa)
    {
        var items = mesa.Items.Select(i => new PedidoItemDto(
            i.Id,
            i.ProductoId,
            i.NombreProducto,
            i.Cantidad,
            i.PrecioUnitario,
            i.Subtotal,
            i.EnviadoACocina,
            i.EsInvitacion,
            i.Notas,
            i.HoraPedido
        )).ToList();

        return new MesaDetalleDto(
            mesa.Id,
            mesa.Numero,
            mesa.Nombre,
            mesa.Estado,
            mesa.Comensales,
            mesa.HoraApertura,
            mesa.Empleado?.Nombre,
            items,
            items.Sum(i => i.Subtotal),
            mesa.ValidateSpecialContext(_settings.TriggerComensales, _settings.TriggerCode)
        );
    }
}
