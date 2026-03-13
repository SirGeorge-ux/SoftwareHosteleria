using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SoftwareHosteleria.Domain.Entities;

namespace SoftwareHosteleria.Application.Interfaces
{
    public interface IMesaService
    {
        Task<Guid> AbrirNuevaMesa(int numero, int comensales, string franja, string codigoComando);
        Task RegistrarIncidenciaMerma(Guid mesaId, Guid itemId, string motivo, string pinEncargado);
        Task<Guid> CrearMesaEnLayout(int numero, string zona);
        Task<IEnumerable<Mesa>> ObtenerMesasPorZona(string zona);
        Task AgregarProductoAMesa(Guid mesaId, Guid productoId, string pinCamarero);
        
        // El método de cierre
        Task<CierreMesaResult> CerrarMesa(Guid mesaId, string pinCamarero);
    }

    public record CierreMesaResult(decimal TotalMesa, bool FacturaGenerada, string MensajeOperacion);
}