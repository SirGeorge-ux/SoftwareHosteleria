import { Component, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ProductoService } from '../../core/services/producto.service';
import { MesaService } from '../../core/services/mesa.service';
import { CategoriaConProductos, Producto } from '../../core/models/producto.model';
import { Mesa, MesaDetalle, PedidoItem } from '../../core/models/mesa.model';
import { ComandaService } from '../../core/services/comanda.service';
import { ProductGridComponent } from './components/product-grid/product-grid.component';
import { TicketPanelComponent } from './components/ticket-panel/ticket-panel.component';
import { PosHeaderComponent } from './components/pos-header/pos-header.component';
import { ActionSidebarComponent } from './components/action-sidebar/action-sidebar.component';
import { CheckoutPanelComponent } from './components/checkout-panel/checkout-panel.component';
import { FacturarMesaRequest } from '../../core/models/mesa.model';
import { LicensingService } from '../../core/services/licensing.service';

@Component({
  selector: 'app-pos',
  standalone: true,
  imports: [
    CommonModule,
    ProductGridComponent,
    TicketPanelComponent,
    PosHeaderComponent,
    ActionSidebarComponent,
    CheckoutPanelComponent,
  ],
  template: `
    <div class="pos-layout">
      <!-- Header -->
      <app-pos-header
        class="pos-header"
        [mesas]="mesas()"
        [mesaActiva]="mesaActiva()"
        (mesaSeleccionada)="onMesaSeleccionada($event)"
        (mesaAbierta)="onMesaAbierta($event)"
      />

      <!-- Main Area: Product Grid or Checkout -->
      <section class="pos-grid-area">
        <app-product-grid
          *ngIf="!showCheckout()"
          [catalogo]="catalogo()"
          [loading]="loadingCatalogo()"
          (productoClick)="onProductoClick($event)"
        />

        <app-checkout-panel
          *ngIf="showCheckout()"
          [mesa]="mesaDetalle()"
          (confirm)="onFacturar($event)"
          (cancel)="onCancelCheckout()"
        />
      </section>

      <!-- Ticket Panel -->
      <aside class="pos-ticket-area">
        <app-ticket-panel
          [mesa]="mesaDetalle()"
          [loading]="loadingMesa()"
        />
      </aside>

      <!-- Action Sidebar -->
      <aside class="pos-actions-area">
        <app-action-sidebar
          [mesaActiva]="mesaActiva()"
          [showCheckout]="showCheckout()"
          (cobrar)="onCobrar()"
          (cerrar)="onCerrar()"
          (liberar)="onLiberar()"
          (enviar)="onEnviar()"
        />
      </aside>
    </div>
  `,
  styleUrl: './pos.component.css'
})
export class PosComponent implements OnInit {
  // State
  catalogo = signal<CategoriaConProductos[]>([]);
  mesas = signal<Mesa[]>([]);
  mesaActiva = signal<Mesa | null>(null);
  mesaDetalle = signal<MesaDetalle | null>(null);
  showCheckout = signal(false);
  loadingCatalogo = signal(true);
  loadingMesa = signal(false);

  constructor(
    private productoService: ProductoService,
    private mesaService: MesaService,
    private comandaService: ComandaService,
    public licensingService: LicensingService
  ) {}

  ngOnInit() {
    this.licensingService.fetchStatus().subscribe();
    this.cargarCatalogo();
    this.cargarMesas();
  }

  cargarCatalogo() {
    this.loadingCatalogo.set(true);
    this.productoService.getCatalogo().subscribe({
      next: (data) => {
        this.catalogo.set(data);
        this.loadingCatalogo.set(false);
      },
      error: () => this.loadingCatalogo.set(false)
    });
  }

  cargarMesas() {
    this.mesaService.getAll().subscribe({
      next: (data) => this.mesas.set(data),
      error: () => console.error('Error al cargar mesas')
    });
  }

  onMesaSeleccionada(mesa: Mesa) {
    this.mesaActiva.set(mesa);
    this.showCheckout.set(false); // Reset checkout view on change
    if (mesa.estado !== 'Libre') {
      this.cargarDetalleMesa(mesa.id);
    } else {
      this.mesaDetalle.set(null);
    }
  }

  onMesaAbierta(mesa: Mesa) {
    this.mesaActiva.set(mesa);
    this.showCheckout.set(false);
    this.cargarDetalleMesa(mesa.id);
    this.cargarMesas();
  }

  cargarDetalleMesa(id: string) {
    this.loadingMesa.set(true);
    this.mesaService.getDetalle(id).subscribe({
      next: (data) => {
        this.mesaDetalle.set(data);
        this.loadingMesa.set(false);
      },
      error: () => this.loadingMesa.set(false)
    });
  }

  onProductoClick(producto: Producto) {
    if (!this.licensingService.statusSignal()?.isOperationalActive) {
      alert("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");
      return;
    }
    const mesa = this.mesaActiva();
    if (!mesa || mesa.estado !== 'Ocupada' || this.showCheckout()) return;

    this.mesaService.agregarProducto({
      mesaId: mesa.id,
      productoId: producto.id,
      cantidad: 1
    }).subscribe({
      next: (detalle) => {
        this.mesaDetalle.set(detalle);
        // Update total in mesa list
        this.mesas.update(mesas =>
          mesas.map(m => m.id === mesa.id
            ? { ...m, totalActual: detalle.total, totalItems: detalle.items.reduce((s, i) => s + i.cantidad, 0) }
            : m
          )
        );
      }
    });
  }

  onEnviar() {
    if (!this.licensingService.statusSignal()?.isOperationalActive) {
      alert("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");
      return;
    }
    const mesa = this.mesaActiva();
    if (!mesa || mesa.estado !== 'Ocupada' || this.showCheckout()) return;

    this.comandaService.enviar({ mesaId: mesa.id }).subscribe({
      next: () => {
        // Refrescar mesa para actualizar el estado de 'enviadoACocina'
        this.cargarDetalleMesa(mesa.id);
        alert('Enviado a cocina correctamente');
      },
      error: (e) => {
        alert('Error al enviar: ' + (e.error?.error || e.message));
      }
    });
  }

  onCobrar() {
    if (!this.licensingService.statusSignal()?.isOperationalActive) {
      alert("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");
      return;
    }
    this.showCheckout.set(true);
  }

  onCancelCheckout() {
    this.showCheckout.set(false);
  }

  onFacturar(request: FacturarMesaRequest) {
    this.mesaService.facturar(request).subscribe({
      next: (ticket) => {
        if (ticket) {
          alert(
            `✅ Factura ${ticket.numeroFacturaCompleto} generada.\n` +
            `Emisor: ${ticket.razonSocialEmisor ?? 'N/A'} (${ticket.cifNifEmisor ?? 'N/A'})\n` +
            `Total: ${ticket.total.toFixed(2)}€ (Base: ${ticket.baseImponible.toFixed(2)}€ + IVA: ${ticket.totalIVA.toFixed(2)}€)\n` +
            `Hash VeriFactu: ${ticket.hashVeriFactu.substring(0, 16)}...`
          );
        } else {
          alert('Operación completada correctamente.');
        }
        this.showCheckout.set(false);
        this.mesaActiva.set(null);
        this.mesaDetalle.set(null);
        this.cargarMesas();
      },
      error: (e) => alert('Error al facturar: ' + (e.error?.error || e.message))
    });
  }

  onCerrar() {
    const mesa = this.mesaActiva();
    if (!mesa) return;
    this.mesaService.cerrar(mesa.id).subscribe({
      next: () => {
        this.cargarMesas();
        this.mesaActiva.set(null);
        this.mesaDetalle.set(null);
      }
    });
  }

  onLiberar() {
    const mesa = this.mesaActiva();
    if (!mesa) return;
    this.mesaService.liberar(mesa.id).subscribe({
      next: () => {
        this.cargarMesas();
        this.mesaActiva.set(null);
        this.mesaDetalle.set(null);
      }
    });
  }
}
