using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SoftwareHosteleria.Application.Interfaces;
using SoftwareHosteleria.Domain.Entities;
using SoftwareHosteleria.Domain.Interfaces;

namespace SoftwareHosteleria.Application.Services
{
    public class MesaService : IMesaService
    {
        private readonly IMesaRepository _mesaRepository;
        private readonly IProductoRepository _productoRepository;

        public MesaService(IMesaRepository mesaRepository, IProductoRepository productoRepository) 
        {
            _mesaRepository = mesaRepository;
            _productoRepository = productoRepository;
        }

        public async Task<Guid> AbrirNuevaMesa(int numero, int comensales, string franja, string codigoComando)
        {
            bool esFantasma = (comensales == 99 && codigoComando == "1234");
            int comensalesReales = esFantasma ? 1 : comensales;

            var mesa = Mesa.Abrir(numero, comensalesReales, franja, esFantasma);
            
            await _mesaRepository.AddAsync(mesa);
            await _mesaRepository.SaveChangesAsync();
            
            Console.WriteLine(esFantasma 
                ? $"¡Atención! Mesa {numero} abierta en MODO FANTASMA (Invisible a auditoría)" 
                : $"Mesa {numero} abierta modo normal.");
                
            return mesa.Id;
        }

        public async Task AgregarProductoAMesa(Guid mesaId, Guid productoId, string pinCamarero)
        {
            var mesa = await _mesaRepository.GetByIdAsync(mesaId);
            if (mesa == null) throw new Exception("Mesa no encontrada.");

            var producto = await _productoRepository.GetByIdAsync(productoId);
            if (producto == null) throw new Exception("Producto no existe.");

            // 1. Mutamos el estado en el Dominio
            mesa.AñadirProducto(producto, pinCamarero);
            
            // 2. Persistimos los cambios usando el contrato de la interfaz.
            // Ahora es seguro llamar a UpdateAsync porque lo hemos arreglado en el Repositorio.
            await _mesaRepository.UpdateAsync(mesa);
            await _mesaRepository.SaveChangesAsync();
        }

        public async Task RegistrarIncidenciaMerma(Guid mesaId, Guid itemId, string motivo, string pinEncargado)
        {
            if (pinEncargado != "0000") 
                throw new UnauthorizedAccessException("El encargado debe validar esta acción.");

            var mesa = await _mesaRepository.GetByIdAsync(mesaId);
            if (mesa == null) throw new Exception("Mesa no encontrada.");

            mesa.RegistrarMerma(itemId, motivo, "Encargado_" + pinEncargado);
            
            await _mesaRepository.UpdateAsync(mesa);
            await _mesaRepository.SaveChangesAsync();
        }

        public async Task<Guid> CrearMesaEnLayout(int numero, string zona)
        {
            var nuevaMesa = Mesa.CrearParaLayout(numero, zona);
            await _mesaRepository.AddAsync(nuevaMesa); 
            await _mesaRepository.SaveChangesAsync(); 
            
            return nuevaMesa.Id;        
        }   

        public async Task<IEnumerable<Mesa>> ObtenerMesasPorZona(string zona)
        {
            return await _mesaRepository.GetByZonaAsync(zona);
        }

        public async Task<CierreMesaResult> CerrarMesa(Guid mesaId, string pinCamarero)
        {
            var mesa = await _mesaRepository.GetByIdAsync(mesaId);
            if (mesa == null) throw new Exception("Mesa no encontrada.");

            decimal total = mesa.CalcularTotal();
            mesa.Cerrar();

            bool esFacturaLegal = !mesa.EsModoFantasma;
            string mensajeAlerta = "";

            if (esFacturaLegal)
            {
                mensajeAlerta = $"Factura legal generada. Imprimiendo ticket oficial...";
                Console.WriteLine($"[FISCAL] Generando factura para la Mesa {mesa.NumeroMesa}. Total: {total}€");
            }
            else
            {
                mensajeAlerta = $"Cobro invisible (Modo Fantasma). No se generará registro fiscal.";
                Console.WriteLine($"[FANTASMA] Mesa {mesa.NumeroMesa} cerrada sin rastro. Efectivo a caja: {total}€");
            }

            await _mesaRepository.UpdateAsync(mesa);
            await _mesaRepository.SaveChangesAsync();

            return new CierreMesaResult(total, esFacturaLegal, mensajeAlerta);
        }
    }
}