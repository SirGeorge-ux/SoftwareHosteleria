using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Domain.Interfaces;
using System.Threading.Tasks;

namespace SoftwareHosteleria.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductoController : ControllerBase
    {
        private readonly IProductoRepository _productoRepository;

        public ProductoController(IProductoRepository productoRepository)
        {
            _productoRepository = productoRepository;
        }

        [HttpGet]
        public async Task<IActionResult> ObtenerCatalogo()
        {
            // Devuelve todo el catálogo con los precios por franja
            var productos = await _productoRepository.GetAllAsync();
            return Ok(productos);
        }
    }
}