using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Comanda enviada a cocina. Agrupa los PedidoItems de una mesa que requieren preparación.
/// Visible en el Kitchen Display System (KDS).
/// </summary>
public class Comanda : BaseEntity
{
    public Guid MesaId { get; set; }
    public int NumeroMesa { get; set; }

    /// <summary>Nombre del camarero que envió la comanda.</summary>
    public string? NombreCamarero { get; set; }

    public EstadoComanda Estado { get; set; } = EstadoComanda.Pendiente;

    public DateTime HoraEnvio { get; set; } = DateTime.UtcNow;
    public DateTime? HoraInicio { get; set; }
    public DateTime? HoraFinalizacion { get; set; }

    /// <summary>Notas generales de la comanda para cocina.</summary>
    public string? Notas { get; set; }

    // Navegación
    public Mesa Mesa { get; set; } = null!;
    public ICollection<ComandaLinea> Lineas { get; set; } = new List<ComandaLinea>();

    // ─── Lógica de negocio ────────────────────────────────

    /// <summary>Minutos transcurridos desde el envío a cocina.</summary>
    public double MinutosTranscurridos =>
        (DateTime.UtcNow - HoraEnvio).TotalMinutes;

    /// <summary>Marca la comanda como en preparación.</summary>
    public void IniciarPreparacion()
    {
        if (Estado != EstadoComanda.Pendiente)
            throw new InvalidOperationException("Solo se puede iniciar preparación desde estado Pendiente.");

        Estado = EstadoComanda.EnPreparacion;
        HoraInicio = DateTime.UtcNow;
    }

    /// <summary>Marca la comanda como terminada.</summary>
    public void Terminar()
    {
        if (Estado != EstadoComanda.EnPreparacion)
            throw new InvalidOperationException("Solo se puede terminar desde estado EnPreparacion.");

        Estado = EstadoComanda.Terminada;
        HoraFinalizacion = DateTime.UtcNow;
    }

    /// <summary>Marca la comanda como entregada al cliente.</summary>
    public void MarcarEntregada()
    {
        if (Estado != EstadoComanda.Terminada)
            throw new InvalidOperationException("Solo se puede entregar desde estado Terminada.");

        Estado = EstadoComanda.Entregada;
    }
}
