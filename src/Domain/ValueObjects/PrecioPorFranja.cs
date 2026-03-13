using System;

namespace SoftwareHosteleria.Domain.ValueObjects
{
    // Usamos 'record' en C# porque es perfecto para Value Objects por su inmutabilidad
    public record PrecioPorFranja
    {
        public string Franja { get; init; } // Dia, Tardeo, Noche
        public decimal Valor { get; init; }

        public PrecioPorFranja(string franja, decimal valor)
        {
            if (valor < 0) throw new ArgumentException("El precio no puede ser negativo.");
            if (string.IsNullOrWhiteSpace(franja)) throw new ArgumentException("La franja es obligatoria.");

            Franja = franja;
            Valor = valor;
        }
    }
}