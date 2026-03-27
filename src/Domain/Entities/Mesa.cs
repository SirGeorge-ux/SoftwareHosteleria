using SoftwareHosteleria.Domain.Enums;

namespace SoftwareHosteleria.Domain.Entities;

/// <summary>
/// Mesa del establecimiento. Gestiona el ciclo de vida completo:
/// Libre → Ocupada → PendienteCobro → Cerrada.
/// Detecta activación de Ghost Mode (comensales == 99 && código == "1234").
/// </summary>
public class Mesa : BaseEntity
{
    public int Numero { get; set; }

    /// <summary>Nombre opcional para la mesa (ej: "Terraza 1", "Barra").</summary>
    public string? Nombre { get; set; }

    public EstadoMesa Estado { get; set; } = EstadoMesa.Libre;

    /// <summary>Número de comensales. 99 = posible activación de Ghost Mode.</summary>
    public int Comensales { get; set; }

    /// <summary>Código de comando introducido al abrir la mesa.</summary>
    public string? CodigoComando { get; set; }

    public DateTime? HoraApertura { get; set; }
    public DateTime? HoraCierre { get; set; }

    /// <summary>Id del empleado que atiende la mesa.</summary>
    public Guid? EmpleadoId { get; set; }

    // Navegación
    public Empleado? Empleado { get; set; }
    public ICollection<PedidoItem> Items { get; set; } = new List<PedidoItem>();
    public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

    // ─── Lógica de negocio ────────────────────────────────

    /// <summary>
    /// Determina si esta mesa opera en Ghost Mode según las reglas:
    /// comensales == 99 AND codigoComando == "1234".
    /// </summary>
    public bool IsGhostMode =>
        Comensales == 99 && CodigoComando == "1234";

    /// <summary>Abre la mesa cambiando su estado a Ocupada.</summary>
    public void Abrir(int comensales, string? codigoComando, Guid? empleadoId)
    {
        if (Estado != EstadoMesa.Libre)
            throw new InvalidOperationException($"La mesa {Numero} no se puede abrir porque está en estado {Estado}.");

        Estado = EstadoMesa.Ocupada;
        Comensales = comensales;
        CodigoComando = codigoComando;
        EmpleadoId = empleadoId;
        HoraApertura = DateTime.UtcNow;
        HoraCierre = null;
    }

    /// <summary>Marca la mesa como pendiente de cobro.</summary>
    public void SolicitarCobro()
    {
        if (Estado != EstadoMesa.Ocupada)
            throw new InvalidOperationException($"La mesa {Numero} no puede solicitar cobro en estado {Estado}.");

        Estado = EstadoMesa.PendienteCobro;
    }

    /// <summary>Cierra la mesa y la libera para nuevos comensales.</summary>
    public void Cerrar()
    {
        if (Estado != EstadoMesa.PendienteCobro && Estado != EstadoMesa.Ocupada)
            throw new InvalidOperationException($"La mesa {Numero} no se puede cerrar en estado {Estado}.");

        Estado = EstadoMesa.Cerrada;
        HoraCierre = DateTime.UtcNow;

    }

    /// <summary>Restablece la mesa como libre para el siguiente turno.</summary>
    public void Liberar()
    {
        if (Estado != EstadoMesa.Cerrada && Estado != EstadoMesa.Ocupada)
            throw new InvalidOperationException($"La mesa {Numero} no se puede liberar desde el estado {Estado}.");

        Estado = EstadoMesa.Libre;
        Comensales = 0;
        CodigoComando = null;
        EmpleadoId = null;
        HoraApertura = null;
        HoraCierre = null;
        Items.Clear();
    }
}
