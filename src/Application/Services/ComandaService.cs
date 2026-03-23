using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Domain.Exceptions;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services;

/// <summary>
/// Servicio de aplicación para la gestión de comandas de cocina (KDS).
/// </summary>
public class ComandaService
{
    private readonly IComandaRepository _comandaRepo;
    private readonly IMesaRepository _mesaRepo;
    private readonly ITenantContext _tenantContext;

    public ComandaService(
        IComandaRepository comandaRepo,
        IMesaRepository mesaRepo,
        ITenantContext tenantContext)
    {
        _comandaRepo = comandaRepo;
        _mesaRepo = mesaRepo;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Obtiene todas las comandas activas (no entregadas) para el KDS.
    /// </summary>
    public async Task<IReadOnlyList<ComandaDto>> GetActivasAsync()
    {
        var comandas = await _comandaRepo.GetActivasConLineasAsync();

        return comandas.Select(c => new ComandaDto(
            c.Id,
            c.NumeroMesa,
            c.NombreCamarero,
            c.Estado,
            c.HoraEnvio,
            c.MinutosTranscurridos,
            c.Notas,
            c.Lineas.Select(l => new ComandaLineaDto(
                l.Id,
                l.NombreProducto,
                l.Cantidad,
                l.Notas,
                l.Eliminada,
                l.MotivoEliminacion
            )).ToList()
        )).ToList();
    }

    /// <summary>
    /// Envía los items no enviados de una mesa como nueva comanda a cocina.
    /// </summary>
    public async Task<ComandaDto> EnviarACocinaAsync(EnviarComandaRequest request)
    {
        if (!_tenantContext.IsOperationalActive)
            throw new LicenseRestrictionException("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");

        var mesa = await _mesaRepo.GetWithItemsAsync(request.MesaId)
            ?? throw new DomainException("Mesa no encontrada.");

        var itemsSinEnviar = mesa.Items.Where(i => !i.EnviadoACocina).ToList();
        if (itemsSinEnviar.Count == 0)
            throw new DomainException("No hay items nuevos para enviar a cocina.");

        var comanda = new Comanda
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantContext.TenantId,
            MesaId = mesa.Id,
            NumeroMesa = mesa.Numero,
            NombreCamarero = mesa.Empleado?.Nombre,
            Notas = request.Notas,
            HoraEnvio = DateTime.UtcNow,
            Lineas = itemsSinEnviar.Select(i => new ComandaLinea
            {
                Id = Guid.NewGuid(),
                TenantId = _tenantContext.TenantId,
                ProductoId = i.ProductoId,
                NombreProducto = i.NombreProducto,
                Cantidad = i.Cantidad,
                Notas = i.Notas
            }).ToList()
        };

        // Marcar items como enviados
        foreach (var item in itemsSinEnviar)
        {
            item.EnviadoACocina = true;
        }

        await _comandaRepo.AddAsync(comanda);
        await _comandaRepo.SaveChangesAsync();

        return MapToDto(comanda);
    }

    /// <summary>
    /// Inicia la preparación de una comanda en cocina.
    /// </summary>
    public async Task<ComandaDto> IniciarPreparacionAsync(Guid comandaId)
    {
        var comanda = await _comandaRepo.GetByIdAsync(comandaId)
            ?? throw new DomainException("Comanda no encontrada.");

        comanda.IniciarPreparacion();
        await _comandaRepo.SaveChangesAsync();

        return MapToDto(comanda);
    }

    /// <summary>
    /// Marca una comanda como terminada.
    /// </summary>
    public async Task<ComandaDto> TerminarAsync(Guid comandaId)
    {
        var comanda = await _comandaRepo.GetByIdAsync(comandaId)
            ?? throw new DomainException("Comanda no encontrada.");

        comanda.Terminar();
        await _comandaRepo.SaveChangesAsync();

        return MapToDto(comanda);
    }

    private static ComandaDto MapToDto(Comanda c)
    {
        return new ComandaDto(
            c.Id,
            c.NumeroMesa,
            c.NombreCamarero,
            c.Estado,
            c.HoraEnvio,
            c.MinutosTranscurridos,
            c.Notas,
            c.Lineas.Select(l => new ComandaLineaDto(
                l.Id,
                l.NombreProducto,
                l.Cantidad,
                l.Notas,
                l.Eliminada,
                l.MotivoEliminacion
            )).ToList()
        );
    }
}
