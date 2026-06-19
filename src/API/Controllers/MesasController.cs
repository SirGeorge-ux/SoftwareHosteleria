using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Services;

namespace SoftwareHosteleria.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MesasController : ControllerBase
{
    private readonly MesaService _mesaService;

    public MesasController(MesaService mesaService)
    {
        _mesaService = mesaService;
    }

    /// <summary>Obtiene todas las mesas con su estado actual.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MesaDto>>> GetAll()
    {
        var mesas = await _mesaService.GetAllAsync();
        return Ok(mesas);
    }

    /// <summary>Obtiene el detalle de una mesa con sus items.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<MesaDetalleDto>> GetDetalle(Guid id)
    {
        try
        {
            var mesa = await _mesaService.GetDetalleAsync(id);
            return Ok(mesa);
        }
        catch (Exception ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>Abre una mesa asignando comensales y empleado.</summary>
    [HttpPost("abrir")]
    public async Task<ActionResult<MesaDto>> Abrir([FromBody] AbrirMesaRequest request)
    {
        try
        {
            var mesa = await _mesaService.AbrirAsync(request);
            return Ok(mesa);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Añade un producto a una mesa abierta.</summary>
    [HttpPost("agregar-producto")]
    public async Task<ActionResult<MesaDetalleDto>> AgregarProducto([FromBody] AgregarProductoRequest request)
    {
        try
        {
            var mesa = await _mesaService.AgregarProductoAsync(request);
            return Ok(mesa);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Factura una mesa (genera ticket legal o ejecuta diagnóstico de sistema).</summary>
    [HttpPost("facturar")]
    public async Task<ActionResult<TicketDto?>> Facturar([FromBody] FacturarMesaRequest request)
    {
        try
        {
            var ticket = await _mesaService.FacturarMesaAsync(request);
            return Ok(ticket);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Cierra una mesa (obsoleto, usar facturar).</summary>
    [HttpPost("{id:guid}/cerrar")]
    public async Task<ActionResult<MesaDto>> Cerrar(Guid id)
    {
        try
        {
            var mesa = await _mesaService.CerrarAsync(id);
            return Ok(mesa);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Libera una mesa cerrada para el siguiente uso.</summary>
    [HttpPost("{id:guid}/liberar")]
    public async Task<IActionResult> Liberar(Guid id)
    {
        try
        {
            await _mesaService.LiberarAsync(id);
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
