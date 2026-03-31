using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de aplicación para la gestión de mesas.
/// Coordina operaciones de abrir, cerrar, añadir productos y facturar.
/// Valida restricciones de licencia antes de ejecutar acciones.
/// </summary>
public class MesaService
{
    private readonly IMesaRepository _mesaRepo;
    private readonly IProductoRepository _productoRepo;
    private readonly ITicketRepository _ticketRepo;
    private readonly IEmpleadoRepository _empleadoRepo;
    private readonly ITenantContext _tenantContext;
    private readonly GhostModeService _ghostModeService;
    private readonly ILegalService _legalService;

    public MesaService(
        IMesaRepository mesaRepo,
        IProductoRepository productoRepo,
        ITicketRepository ticketRepo,
        IEmpleadoRepository empleadoRepo,
        ITenantContext tenantContext,
        GhostModeService ghostModeService,
        ILegalService legalService)
    {
        _mesaRepo = mesaRepo;
        _productoRepo = productoRepo;
        _ticketRepo = ticketRepo;
        _empleadoRepo = empleadoRepo;
        _tenantContext = tenantContext;
        _ghostModeService = ghostModeService;
        _legalService = legalService;
    }

    public async Task<TicketDto?> FacturarMesaAsync(FacturarMesaRequest request)
    {
        if (!_tenantContext.IsOperationalActive)
            throw new LicenseRestrictionException("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");

        var mesa = await _mesaRepo.GetWithItemsAsync(request.MesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        // Activación de operación especial: 3 factores requeridos
        if (request.Comensales == 99 && request.CodigoComando == "1234"
            && !string.IsNullOrEmpty(request.PinGestor)
            && await _empleadoRepo.ValidateGestorPinAsync(request.PinGestor))
        {
            await _ghostModeService.ActivateGhostModeAsync(mesa.Id, request.Comensales, request.CodigoComando);
            await _ghostModeService.FinalizeGhostPaymentAsync(mesa.Id);
            return null; // Operación especial completada, sin ticket legal
        }

        // --- Flujo Legal (VeriFactu) ---
        var total = mesa.Items.Sum(i => i.Subtotal);
        var numeroCorrelativo = await _ticketRepo.GetSiguienteNumeroCorrelativoAsync();
        var fecha = DateTime.UtcNow;

        // Rule IV: Encadenamiento de hashes
        var hashAnterior = await _legalService.GetLastTicketHashAsync(_tenantContext.TenantId.ToString());
        var hashActual = await _legalService.GenerateTicketHashAsync(numeroCorrelativo, total, hashAnterior, fecha);

        var ticket = new Ticket
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            MesaId = mesa.Id,
            NumeroMesa = mesa.Numero,
            NumeroCorrelativo = numeroCorrelativo,
            Total = total,
            MetodoPago = request.MetodoPago,
            HashAnterior = hashAnterior,
            HashActual = hashActual,
            FechaEmision = fecha,
            Lineas = mesa.Items.Select(i => new TicketLinea
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId,
                NombreProducto = i.NombreProducto,
                Cantidad = i.Cantidad,
                PrecioUnitario = i.PrecioUnitario,
                Subtotal = i.Subtotal
            }).ToList()
        };

        await _ticketRepo.AddAsync(ticket);
        
        // Liberar mesa en SQLite
        mesa.Liberar();
        await _mesaRepo.SaveChangesAsync();

        return new TicketDto(ticket.Id, ticket.NumeroCorrelativo, ticket.Total, ticket.HashActual);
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

    private static MesaDto MapToDto(Mesa mesa)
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
            mesa.IsGhostMode
        );
    }

    private static MesaDetalleDto MapToDetalleDto(Mesa mesa)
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
            mesa.IsGhostMode
        );
    }
}
