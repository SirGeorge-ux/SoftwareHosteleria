using Microsoft.AspNetCore.Mvc;
using SoftwareHosteleria.Application.Interfaces;
using System;
using System.Threading.Tasks;

namespace SoftwareHosteleria.Api.Controllers
{
    // 1. Los atributos deben ir EXCLUSIVAMENTE encima de la clase Controller
    [ApiController]
    [Route("api/[controller]")]
    public class MesaController : ControllerBase
    {
        private readonly IMesaService _mesaService;

        public MesaController(IMesaService mesaService)
        {
            _mesaService = mesaService;
        }

        [HttpPost("abrir")]
        public async Task<IActionResult> Abrir([FromBody] AbrirMesaRequest request)
        {
            try
            {
                // Solución al Warning CS8604: Si CodigoComando es null, enviamos ""
                var comandoSeguro = request.CodigoComando ?? string.Empty;

                var mesaId = await _mesaService.AbrirNuevaMesa(
                    request.NumeroMesa, 
                    request.Comensales, 
                    request.Franja, 
                    comandoSeguro);

                return Ok(new { Message = "Operación realizada", Id = mesaId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }

        [HttpPost("{id}/productos")]
        public async Task<IActionResult> AgregarProducto(Guid id, [FromBody] AgregarProductoRequest request)
        {
            try
            {
                // Ahora la interfaz ya reconoce este método
                await _mesaService.AgregarProductoAMesa(id, request.ProductoId, request.PinCamarero);
                return Ok(new { Message = "Producto añadido a la mesa exitosamente." });
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }

    [HttpPost("{id}/cerrar")]
        public async Task<IActionResult> CerrarMesa(Guid id, [FromBody] CerrarMesaRequest request)
        {
            try
            {
                var resultado = await _mesaService.CerrarMesa(id, request.PinCamarero);
                return Ok(resultado);
            }
            catch (Exception ex)
            {
                return BadRequest(new { Error = ex.Message });
            }
        }
    }


    // 2. Por limpieza, los records (DTOs) los colocamos al final del archivo 
    // (o idealmente en su propio archivo en la carpeta Dtos)
    public record AbrirMesaRequest(int NumeroMesa, int Comensales, string Franja, string? CodigoComando);
    public record AgregarProductoRequest(Guid ProductoId, string PinCamarero);
    public record CerrarMesaRequest(string PinCamarero);

}