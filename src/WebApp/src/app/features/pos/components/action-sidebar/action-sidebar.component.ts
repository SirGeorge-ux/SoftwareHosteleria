import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Mesa } from '../../../../core/models/mesa.model';
import { LicensingService } from '../../../../core/services/licensing.service';

@Component({
  selector: 'app-action-sidebar',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="sidebar">
      <!-- Cobrar Button (principal) -->
      <button
        class="action-btn cobrar-btn"
        [class.active]="showCheckout"
        [disabled]="!licensingService.statusSignal()?.isOperationalActive || !mesaActiva || (mesaActiva.estado !== 'Ocupada' && !showCheckout)"
        (click)="cobrar.emit()"
      >
        <span class="action-icon">💳</span>
        <span class="action-label">{{ showCheckout ? 'Pagando...' : 'Cobrar' }}</span>
      </button>


      <div class="sidebar-divider"></div>

      <!-- Secondary Actions -->
      <button class="action-btn secondary" [disabled]="!mesaActiva || showCheckout">
        <span class="action-icon">💾</span>
        <span class="action-label">Guardar</span>
      </button>
 
      <button class="action-btn secondary" [disabled]="!licensingService.statusSignal()?.isOperationalActive || !mesaActiva || showCheckout" (click)="enviar.emit()">
        <span class="action-icon">📝</span>
        <span class="action-label">Apuntar</span>
      </button>
 
      <button class="action-btn secondary" [disabled]="!mesaActiva || showCheckout">
        <span class="action-icon">👁️</span>
        <span class="action-label">Ver Ctas.</span>
      </button>
 
      <button class="action-btn secondary" [disabled]="!mesaActiva || showCheckout">
        <span class="action-icon">🔄</span>
        <span class="action-label">Aparcar Cuenta</span>
      </button>
 
      <div class="sidebar-divider"></div>
 
      <button class="action-btn secondary" [disabled]="!mesaActiva || showCheckout">
        <span class="action-icon">🔀</span>
        <span class="action-label">Añadir cambio</span>
      </button>
 
      <button class="action-btn secondary" [disabled]="!mesaActiva || showCheckout">
        <span class="action-icon">🗃️</span>
        <span class="action-label">Abrir Cajón</span>
      </button>

      <div class="sidebar-spacer"></div>

      <!-- Cerrar + Liberar -->
      @if (mesaActiva && mesaActiva.estado === 'Ocupada') {
        <button class="action-btn danger" (click)="cerrar.emit()">
          <span class="action-icon">🔒</span>
          <span class="action-label">Cerrar</span>
        </button>
      }

      @if (mesaActiva && (mesaActiva.estado === 'Cerrada' || mesaActiva.estado === 'PendienteCobro')) {
        <button class="action-btn warning" (click)="liberar.emit()">
          <span class="action-icon">🔓</span>
          <span class="action-label">Liberar</span>
        </button>
      }

      <!-- Volver -->
      <button class="action-btn volver-btn">
        <span class="action-icon">↩️</span>
        <span class="action-label">Volver</span>
      </button>
    </div>
  `,
  styleUrl: './action-sidebar.component.css'
})
export class ActionSidebarComponent {
  constructor(public licensingService: LicensingService) {}

  @Input() mesaActiva: Mesa | null = null;
  @Input() showCheckout: boolean = false;
  
  @Output() cobrar = new EventEmitter<void>();
  @Output() cerrar = new EventEmitter<void>();
  @Output() liberar = new EventEmitter<void>();
  @Output() enviar = new EventEmitter<void>();
}

