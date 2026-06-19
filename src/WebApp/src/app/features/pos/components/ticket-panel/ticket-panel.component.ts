import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MesaDetalle, PedidoItem } from '../../../../core/models/mesa.model';

@Component({
  selector: 'app-ticket-panel',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="ticket-container">
      @if (mesa) {
        <!-- Ticket Header -->
        <div class="ticket-header">
          <div class="ticket-mesa-info">
            <span class="ticket-mesa-num">Mesa {{ mesa.numero }}</span>
            @if (mesa.isSystemDiagnostic) {
              <span class="diag-indicator"></span>
            }
          </div>
          <span class="ticket-empleado">{{ mesa.nombreEmpleado || 'Sin camarero' }}</span>
        </div>

        <!-- Ticket Table Header -->
        <div class="ticket-table-header">
          <span class="col-article">Artículo</span>
          <span class="col-qty">Ud.</span>
          <span class="col-price">P.V.P</span>
          <span class="col-subtotal">Importe</span>
        </div>

        <!-- Ticket Items -->
        <div class="ticket-items">
          @for (item of mesa.items; track item.id; let i = $index) {
            <div class="ticket-row" [class.alt]="i % 2 === 1" [class.invitacion]="item.esInvitacion">
              <span class="col-article truncate" [title]="item.nombreProducto">
                {{ item.nombreProducto }}
                @if (item.notas) {
                  <span class="item-notes">{{ item.notas }}</span>
                }
              </span>
              <span class="col-qty">{{ item.cantidad }}</span>
              <span class="col-price">{{ item.precioUnitario | currency:'EUR':'symbol':'1.2-2' }}</span>
              <span class="col-subtotal">{{ item.subtotal | currency:'EUR':'symbol':'1.2-2' }}</span>
            </div>
          }

          @if (mesa.items.length === 0) {
            <div class="ticket-empty">
              <span class="empty-icon">📋</span>
              <span>Sin productos</span>
              <span class="empty-hint">Selecciona productos del grid</span>
            </div>
          }
        </div>

        <!-- Ticket Total -->
        <div class="ticket-total">
          <div class="total-row">
            <span class="total-label">Total:</span>
            <span class="total-value">{{ mesa.total | currency:'EUR':'symbol':'1.2-2' }}</span>
          </div>
        </div>

        <!-- Cuenta Label -->
        <div class="ticket-cuenta">
          <span>Cuenta:</span>
        </div>
      } @else {
        <!-- No mesa selected -->
        <div class="ticket-empty-state">
          <span class="empty-state-icon">🪑</span>
          <span class="empty-state-title">Ninguna mesa seleccionada</span>
          <span class="empty-state-hint">Selecciona una mesa desde el menú superior</span>
        </div>
      }

      @if (loading) {
        <div class="ticket-loading">
          <div class="loading-spinner"></div>
        </div>
      }
    </div>
  `,
  styleUrl: './ticket-panel.component.css'
})
export class TicketPanelComponent {
  @Input() mesa: MesaDetalle | null = null;
  @Input() loading = false;
}
