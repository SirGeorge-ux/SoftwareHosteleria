using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Services;

namespace SoftwareHosteleria.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ComandasController : ControllerBase
{
    private readonly ComandaService _comandaService;

    public ComandasController(ComandaService comandaService)
    {
        _comandaService = comandaService;
    }

    /// <summary>Obtiene las comandas activas para el KDS (Kitchen Display System).</summary>
    [HttpGet("activas")]
    public async Task<ActionResult<IReadOnlyList<ComandaDto>>> GetActivas()
    {
        var comandas = await _comandaService.GetActivasAsync();
        return Ok(comandas);
    }

    /// <summary>Envía los items no enviados de una mesa como comanda a cocina.</summary>
    [HttpPost("enviar")]
    public async Task<ActionResult<ComandaDto>> EnviarACocina([FromBody] EnviarComandaRequest request)
    {
        try
        {
            var comanda = await _comandaService.EnviarACocinaAsync(request);
            return Ok(comanda);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Marca una comanda como "en preparación".</summary>
    [HttpPost("{id:guid}/preparar")]
    public async Task<ActionResult<ComandaDto>> IniciarPreparacion(Guid id)
    {
        try
        {
            var comanda = await _comandaService.IniciarPreparacionAsync(id);
            return Ok(comanda);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    /// <summary>Marca una comanda como terminada.</summary>
    [HttpPost("{id:guid}/terminar")]
    public async Task<ActionResult<ComandaDto>> Terminar(Guid id)
    {
        try
        {
            var comanda = await _comandaService.TerminarAsync(id);
            return Ok(comanda);
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
}
