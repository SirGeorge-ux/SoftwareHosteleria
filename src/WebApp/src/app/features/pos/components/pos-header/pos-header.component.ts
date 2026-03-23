import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Mesa, AbrirMesaRequest } from '../../../../core/models/mesa.model';
import { MesaService } from '../../../../core/services/mesa.service';
import { LicensingService } from '../../../../core/services/licensing.service';

@Component({
  selector: 'app-pos-header',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <header class="header">
      <!-- Mesa Selector -->
      <div class="header-section mesa-selector">
        <button class="mesa-btn" [class.active]="showMesaDropdown" (click)="showMesaDropdown = !showMesaDropdown">
          <span class="mesa-icon">🪑</span>
          @if (mesaActiva) {
            <span class="mesa-label">Mesa {{ mesaActiva.numero }}</span>
            <span class="mesa-estado" [class]="'estado-' + mesaActiva.estado.toLowerCase()">
              {{ mesaActiva.estado }}
            </span>
          } @else {
            <span class="mesa-label">Seleccionar Mesa</span>
          }
          <span class="chevron">▾</span>
        </button>

        @if (showMesaDropdown) {
          <div class="mesa-dropdown glass animate-scale-in">
            <div class="dropdown-header">
              <span>Seleccionar Mesa</span>
              <button class="close-btn" (click)="showMesaDropdown = false">✕</button>
            </div>
            <div class="mesa-grid">
              @for (mesa of mesas; track mesa.id) {
                <button
                  class="mesa-cell"
                  [class]="'estado-bg-' + mesa.estado.toLowerCase()"
                  [class.selected]="mesaActiva?.id === mesa.id"
                  (click)="selectMesa(mesa)"
                >
                  <span class="mesa-num">{{ mesa.numero }}</span>
                  <span class="mesa-name truncate">{{ mesa.nombre }}</span>
                  @if (mesa.estado !== 'Libre') {
                    <span class="mesa-total">{{ mesa.totalActual | currency:'EUR':'symbol':'1.2-2' }}</span>
                  }
                </button>
              }
            </div>
          </div>
        }
      </div>

      <!-- Tarifa -->
      <div class="header-section">
        <span class="header-tag">Tarifa 1</span>
      </div>

      <!-- Info Cliente -->
      <div class="header-section client-info">
        <span class="header-label">Cliente:</span>
        <span class="header-value">No seleccionado</span>
      </div>

      <!-- License Indicator -->
      <div class="header-section license-status" *ngIf="licensingService.statusSignal() as status">
        <span class="indicator" [class.active]="status.isOperationalActive" [class.locked]="!status.isOperationalActive">
          {{ !status.isActive ? 'Licencia Caducada' : (!status.isOperationalActive ? 'Fuera de Horario' : 'Operativo') }}
        </span>
      </div>

      <!-- Header Actions -->
      <div class="header-section header-actions">
        <button class="header-action-btn">Arqueo</button>
        <button class="header-action-btn">Salida Caja</button>
        <button class="header-action-btn">Ticket</button>
        <button class="header-action-btn accent">CE</button>
      </div>

      @if (showMesaDropdown) {
        <div class="backdrop" (click)="showMesaDropdown = false"></div>
      }
    </header>
  `,
  styleUrl: './pos-header.component.css'
})
export class PosHeaderComponent {
  @Input() mesas: Mesa[] = [];
  @Input() mesaActiva: Mesa | null = null;
  @Output() mesaSeleccionada = new EventEmitter<Mesa>();
  @Output() mesaAbierta = new EventEmitter<Mesa>();

  showMesaDropdown = false;

  constructor(private mesaService: MesaService, public licensingService: LicensingService) {}

  selectMesa(mesa: Mesa) {
    if (mesa.estado === 'Libre') {
      if (!this.licensingService.statusSignal()?.isOperationalActive) {
        alert("Operación bloqueada: el sistema se encuentra fuera del horario operativo contratado.");
        return;
      }
      // Auto-abrir mesa con 2 comensales
      this.mesaService.abrir({ numero: mesa.numero, comensales: 2 }).subscribe({
        next: (mesaAbierta) => {
          this.mesaAbierta.emit(mesaAbierta);
          this.showMesaDropdown = false;
        }
      });
    } else {
      this.mesaSeleccionada.emit(mesa);
      this.showMesaDropdown = false;
    }
  }
}
