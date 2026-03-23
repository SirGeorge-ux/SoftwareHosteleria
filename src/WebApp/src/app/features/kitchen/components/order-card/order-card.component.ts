import { Component, Input, Output, EventEmitter, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Comanda } from '../../../../core/services/comanda.service';

@Component({
  selector: 'app-order-card',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="order-card" [class]="'estado-' + comanda.estado.toLowerCase()">
      <!-- Header -->
      <div class="card-header">
        <div class="mesa-badge">Mesa {{ comanda.mesaNumero }}</div>
        <div class="timer" [class.warning]="isWarning" [class.danger]="isDanger">
          {{ timerDisplay }}
        </div>
      </div>

      <!-- Items -->
      <div class="card-items">
        @for (item of comanda.items; track item.id) {
          <div class="item-row">
            <span class="item-qty">{{ item.cantidad }}x</span>
            <span class="item-name">{{ item.productoNombre }}</span>
            @if (item.notas) {
              <p class="item-notes">{{ item.notas }}</p>
            }
          </div>
        }
      </div>

      <!-- Actions -->
      <div class="card-actions">
        @if (comanda.estado === 'Pendiente') {
          <button class="kds-btn btn-preparar" (click)="preparar.emit(comanda.id)">
            Preparar
          </button>
        } @else if (comanda.estado === 'EnPreparacion') {
          <button class="kds-btn btn-terminar" (click)="terminar.emit(comanda.id)">
            Terminar
          </button>
        }
      </div>
    </div>
  `,
  styleUrl: './order-card.component.css'
})
export class OrderCardComponent implements OnInit, OnDestroy {
  @Input({ required: true }) comanda!: Comanda;
  @Output() preparar = new EventEmitter<string>();
  @Output() terminar = new EventEmitter<string>();

  timerDisplay = '00:00';
  isWarning = false;
  isDanger = false;
  private timer: any;

  ngOnInit() {
    this.updateTimer();
    this.timer = setInterval(() => this.updateTimer(), 1000);
  }

  ngOnDestroy() {
    if (this.timer) {
      clearInterval(this.timer);
    }
  }

  updateTimer() {
    if (this.comanda.estado === 'Terminada' || this.comanda.estado === 'Entregada') {
      const start = new Date(this.comanda.horaCreacion).getTime();
      const end = new Date(this.comanda.horaTerminada || new Date()).getTime();
      this.formatTimer(end - start);
      return;
    }

    const start = new Date(this.comanda.horaCreacion).getTime();
    const now = new Date().getTime();
    const elapsed = now - start;
    
    // Warning after 10 mins, Danger after 20 
    const minutes = Math.floor(elapsed / 60000);
    this.isWarning = minutes >= 10 && minutes < 20;
    this.isDanger = minutes >= 20;

    this.formatTimer(elapsed);
  }

  formatTimer(ms: number) {
    const totalSeconds = Math.floor(ms / 1000);
    const m = Math.floor(totalSeconds / 60);
    const s = totalSeconds % 60;
    this.timerDisplay = `${m.toString().padStart(2, '0')}:${s.toString().padStart(2, '0')}`;
  }
}
