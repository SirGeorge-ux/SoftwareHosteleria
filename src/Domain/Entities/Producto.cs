using System;
using System.Collections.Generic;
using System.Linq;
using SoftwareHosteleria.Domain.ValueObjects;

namespace SoftwareHosteleria.Domain.Entities
{
    public class Producto
    {
        public Guid Id { get; private set; }
        public string Nombre { get; private set; } = string.Empty;
        public string Categoria { get; private set; } = string.Empty;
        
        // La lista de precios según la franja
        private readonly List<PrecioPorFranja> _precios = new();
        public IReadOnlyCollection<PrecioPorFranja> Precios => _precios.AsReadOnly();

        public bool RequiereValidacionDuplicado { get; private set; }

        // 1. CONSTRUCTOR VACÍO PARA ENTITY FRAMEWORK (El truco mágico)
        private Producto() { }

        // 2. CONSTRUCTOR DE DOMINIO (Para nuestro uso en código)
        // Fíjate que el parámetro ahora se llama exactamente igual que la propiedad
        public Producto(Guid id, string nombre, string categoria, bool requiereValidacionDuplicado)
        {
            Id = id;
            Nombre = nombre;
            Categoria = categoria;
            RequiereValidacionDuplicado = requiereValidacionDuplicado;
        }

        public void AsignarPrecio(string franja, decimal valor)
        {
            // Si ya existe un precio para esa franja, lo eliminamos para actualizar
            _precios.RemoveAll(p => p.Franja == franja);
            _precios.Add(new PrecioPorFranja(franja, valor));
        }

        public decimal ObtenerPrecioParaFranja(string franjaActual)
        {
            // Usamos StringComparison.OrdinalIgnoreCase para ignorar mayúsculas y minúsculas
            var precio = _precios.FirstOrDefault(p => 
                p.Franja.Equals(franjaActual, StringComparison.OrdinalIgnoreCase));
                
            return precio?.Valor ?? throw new Exception($"No hay precio definido para la franja '{franjaActual}'. Opciones válidas: Día, Tardeo, Noche.");
        }
    }
}