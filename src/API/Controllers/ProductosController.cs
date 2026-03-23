using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.DTOs;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Enums;
using SoftwareHosteleria.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace SoftwareHosteleria.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductosController : ControllerBase
{
    private readonly IProductoService _productoService;

    public ProductosController(IProductoService productoService)
    {
        _productoService = productoService;
    }

    /// <summary>
    /// Obtiene el catálogo completo agrupado por categorías para el terminal POS.
    /// </summary>
    [HttpGet("catalogo")]
    public async Task<ActionResult<IReadOnlyList<CategoriaConProductosDto>>> GetCatalogo([FromQuery] FranjaHoraria? franja)
    {
        var catalogo = await _productoService.GetCatalogoAsync(franja);
        return Ok(catalogo);
    }

    /// <summary>
    /// Obtiene solo la lista de categorías activas.
    /// </summary>
    [HttpGet("categorias")]
    public async Task<ActionResult<IReadOnlyList<CategoriaDto>>> GetCategorias()
    {
        var categorias = await _productoService.GetCategoriasAsync();
        return Ok(categorias);
    }
}
