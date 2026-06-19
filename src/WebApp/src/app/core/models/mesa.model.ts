import { EstadoMesa, MetodoPago } from './producto.model';

export interface Mesa {
  id: string;
  numero: number;
  nombre: string | null;
  estado: EstadoMesa;
  comensales: number;
  horaApertura: string | null;
  nombreEmpleado: string | null;
  totalActual: number;
  totalItems: number;
  isSystemDiagnostic: boolean;
}

export interface MesaDetalle {
  id: string;
  numero: number;
  nombre: string | null;
  estado: EstadoMesa;
  comensales: number;
  horaApertura: string | null;
  nombreEmpleado: string | null;
  items: PedidoItem[];
  total: number;
  isSystemDiagnostic: boolean;
}

export interface PedidoItem {
  id: string;
  productoId: string;
  nombreProducto: string;
  cantidad: number;
  precioUnitario: number;
  subtotal: number;
  enviadoACocina: boolean;
  esInvitacion: boolean;
  notas: string | null;
  horaPedido: string;
}

export interface AbrirMesaRequest {
  numero: number;
  comensales: number;
  codigoComando?: string;
  empleadoId?: string;
}

export interface AgregarProductoRequest {
  mesaId: string;
  productoId: string;
  cantidad?: number;
  notas?: string;
  esInvitacion?: boolean;
}

export interface FacturarMesaRequest {
  mesaId: string;
  metodoPago: MetodoPago;
  comensales: number;
  codigoComando?: string;
  pinGestor?: string;
}

export interface TicketDto {
  id: string;
  numeroCorrelativo: number;
  numeroFacturaCompleto: string;
  total: number;
  baseImponible: number;
  totalIVA: number;
  hashVeriFactu: string;
  razonSocialEmisor: string | null;
  cifNifEmisor: string | null;
  codigoQR: string | null;
}

