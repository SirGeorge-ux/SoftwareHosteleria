export interface Categoria {
  id: string;
  nombre: string;
  colorHex: string;
  orden: number;
  franjaDisponible: FranjaHoraria | null;
  activa: boolean;
}

export interface CategoriaConProductos {
  id: string;
  nombre: string;
  colorHex: string;
  orden: number;
  productos: Producto[];
}

export interface Producto {
  id: string;
  nombre: string;
  precio: number;
  franjaDisponible: FranjaHoraria | null;
  orden: number;
  activo: boolean;
  codigoCorto: string | null;
  categoriaId: string;
  categoriaNombre: string | null;
}

export type FranjaHoraria = 'Dia' | 'Tardeo' | 'Noche';
export type EstadoMesa = 'Libre' | 'Ocupada' | 'PendienteCobro' | 'Cerrada';
export type MetodoPago = 'Efectivo' | 'Tarjeta' | 'Otro';
export type EstadoComanda = 'Pendiente' | 'EnPreparacion' | 'Terminada' | 'Entregada';
