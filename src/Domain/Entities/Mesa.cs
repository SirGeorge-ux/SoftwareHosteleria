using System;
using System.Collections.Generic;
using System.Linq;

namespace SoftwareHosteleria.Domain.Entities
{
    public class Mesa
    {
        // Identificadores básicos
        public Guid Id { get; private set; }
        public int NumeroMesa { get; private set; }
        public int Comensales { get; private set; }
        
        public string? Zona { get; private set; } 
        
        // Estado operativo
        public bool EsModoFantasma { get; private set; }
        public string FranjaActiva { get; private set; } = string.Empty; 
        public bool EstaAbierta { get; private set; }

        // La lista de productos (Items de la comanda)
        private readonly List<PedidoItem> _items = new();
        public IReadOnlyCollection<PedidoItem> Items => _items.AsReadOnly();

        // Constructor privado para Entity Framework
        private Mesa() { }

        public static Mesa Abrir(int numero, int comensales, string franja, bool fantasma = false)
        {
            return new Mesa
            {
                Id = Guid.NewGuid(),
                NumeroMesa = numero,
                Comensales = comensales,
                FranjaActiva = franja, 
                EsModoFantasma = fantasma,
                EstaAbierta = true
            };
        }

        public static Mesa CrearParaLayout(int numero, string zona)
        {
            return new Mesa
            {
                Id = Guid.NewGuid(),
                NumeroMesa = numero,
                Zona = zona,
                Comensales = 0,
                FranjaActiva = "Cerrada", 
                EsModoFantasma = false,
                EstaAbierta = false
            };
        }

        public void AñadirProducto(Producto producto, string usuarioSolicitante)
        {
            decimal precioAplicado = producto.ObtenerPrecioParaFranja(this.FranjaActiva);

            if (producto.RequiereValidacionDuplicado)
            {
                var hacePoco = DateTime.UtcNow.AddMinutes(-10);
                var duplicado = _items.Any(i => 
                    i.ProductoId == producto.Id && 
                    i.Estado != "Merma" && 
                    i.FechaCreacion > hacePoco);

                if (duplicado)
                {
                    Console.WriteLine($"AVISO: {producto.Nombre} ya fue pedido hace poco para esta mesa.");
                }
            }

            if (producto.Categoria == "Combinado" || producto.Categoria == "Copa")
            {
                var totalBebidasIguales = _items.Count(i => i.ProductoId == producto.Id && i.Estado != "Merma");
                if (totalBebidasIguales >= this.Comensales)
                {
                    Console.WriteLine($"ALERTA: Se están pidiendo más {producto.Nombre} que comensales hay en la mesa.");
                }
            }

            _items.Add(new PedidoItem(producto.Id, producto.Nombre, precioAplicado, producto.Categoria, usuarioSolicitante));
        }

        public void RegistrarMerma(Guid itemId, string motivo, string usuarioSolicitante)
        {
            var item = _items.FirstOrDefault(i => i.Id == itemId);
            if (item != null)
            {
                item.MarcarComoMerma(motivo, usuarioSolicitante);
            }
        }

        public decimal CalcularTotal()
        {
            return _items.Where(i => i.Estado == "Servido").Sum(i => i.Precio);
        }

        public void Cerrar()
        {
            if (!EstaAbierta) 
                throw new Exception("La mesa ya está cerrada.");
                
            EstaAbierta = false;
            FranjaActiva = "Cerrada";
        }
    }

    public class PedidoItem
    {
        public Guid Id { get; private set; }
        public Guid ProductoId { get; private set; }
        public string Nombre { get; private set; }
        public decimal Precio { get; private set; }
        public string Categoria { get; private set; }
        public string Estado { get; private set; } 
        
        public string? MotivoMerma { get; private set; } 
        public string? SolicitadoPor { get; private set; }
        
        public DateTime FechaCreacion { get; private set; } 

        public PedidoItem(Guid productoId, string nombre, decimal precio, string categoria, string solicitadoPor)
        {
            Id = Guid.NewGuid();
            ProductoId = productoId;
            Nombre = nombre;
            Precio = precio;
            Categoria = categoria;
            Estado = "Servido";
            SolicitadoPor = solicitadoPor;
            FechaCreacion = DateTime.UtcNow; 
        }

        public void MarcarComoMerma(string motivo, string usuario)
        {
            Estado = "Merma";
            MotivoMerma = motivo;
        }
    }
}