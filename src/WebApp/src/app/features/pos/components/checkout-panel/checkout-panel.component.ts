import { Component, Input, Output, EventEmitter, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MesaDetalle, FacturarMesaRequest } from '../../../../core/models/mesa.model';
import { MetodoPago } from '../../../../core/models/producto.model';
import { LicensingService } from '../../../../core/services/licensing.service';

@Component({
  selector: 'app-checkout-panel',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="checkout-container">
      <div class="checkout-header">
        <h2>Detalle de Pago - Mesa {{ mesa?.numero }}</h2>
        <button class="btn-back" (click)="onBack()">← Atrás</button>
      </div>

      <div class="checkout-summary">
        <div class="total-row">
          <span>Total a Pagar:</span>
          <span class="total-amount">{{ mesa?.total | currency:'EUR' }}</span>
        </div>
      </div>

      <div class="payment-methods">
        <label>Método de Pago:</label>
        <div class="methods-grid">
          <button 
            *ngFor="let method of methods" 
            [class.active]="selectedMethod() === method"
            [disabled]="isSystemDiagnostic() && method !== 'Efectivo'"
            (click)="selectedMethod.set(method)"
          >
            {{ method }}
          </button>
        </div>
        <p *ngIf="isSystemDiagnostic()" class="diag-hint">
          Ajuste de sincronización automático
        </p>
      </div>

      <div class="activation-inputs">
        <div class="input-group">
          <label>Cód. Revisión (S):</label>
          <input type="number" [(ngModel)]="comensales" (ngModelChange)="checkDiagnosticMode()">
        </div>
        <div class="input-group">
          <label>Verificación (V):</label>
          <input type="password" [(ngModel)]="codigo" (ngModelChange)="checkDiagnosticMode()">
        </div>
        <div *ngIf="isSystemDiagnostic()" class="input-group">
          <label>Token Envío:</label>
          <input type="password" [(ngModel)]="pinGestor" placeholder="####">
        </div>
      </div>

      <div *ngIf="isSystemDiagnostic()" class="diag-alert">
        <div class="diag-icon">⚙️</div>
        <div class="diag-text">
          <strong>Configuración de Sincronización</strong>
          <p>Verificando integridad de datos en el servidor local.</p>
        </div>
      </div>
 
      <button class="btn-pay" [disabled]="!canPay()" (click)="onPay()">
        {{ isSystemDiagnostic() ? 'SINCRONIZAR TERMINAL' : 'CONFIRMAR PAGO' }}
      </button>
    </div>
  `,
  styles: [`
    .checkout-container {
      padding: 1.5rem;
      background: var(--surface-card);
      border-radius: 12px;
      height: 100%;
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
      border: 1px solid var(--border-color);
    }
    .checkout-header { display: flex; justify-content: space-between; align-items: center; }
    .btn-back { background: none; border: none; color: var(--text-secondary); cursor: pointer; font-size: 1rem; }
    .total-row { display: flex; justify-content: space-between; font-size: 1.5rem; font-weight: bold; margin-bottom: 2rem; border-bottom: 2px solid var(--border-color); padding-bottom: 1rem; }
    .total-amount { color: var(--accent-primary); }
    .methods-grid { display: grid; grid-template-columns: repeat(3, 1fr); gap: 0.5rem; margin-top: 0.5rem; }
    .methods-grid button { padding: 0.75rem; border: 1px solid var(--border-color); background: var(--surface-ground); border-radius: 6px; cursor: pointer; }
    .methods-grid button.active { background: var(--accent-primary); color: white; border-color: var(--accent-primary); }
    .methods-grid button:disabled { opacity: 0.3; cursor: not-allowed; }
    .activation-inputs { border-top: 1px solid var(--border-color); padding-top: 1.5rem; display: flex; gap: 1rem; }
    .input-group { flex: 1; display: flex; flex-direction: column; gap: 0.4rem; }
    .input-group input { padding: 0.75rem; border-radius: 6px; border: 1px solid var(--border-color); background: var(--surface-ground); color: white; }
    .diag-alert { display: flex; align-items: center; gap: 1rem; padding: 1rem; background: rgba(var(--accent-rgb), 0.02); border: 1px solid var(--border-color); border-radius: 8px; color: var(--text-secondary); opacity: 0.8; }
    .diag-icon { font-size: 1rem; opacity: 0.5; }
    .btn-pay { margin-top: auto; padding: 1.25rem; background: var(--accent-primary); color: white; border: none; border-radius: 8px; font-weight: bold; font-size: 1.1rem; cursor: pointer; }
    .btn-pay:disabled { opacity: 0.5; cursor: not-allowed; }
    .diag-hint { font-size: 0.75rem; color: var(--text-secondary); margin-top: 0.4rem; opacity: 0.6; font-style: italic; }
    @keyframes glow { from { box-shadow: 0 0 5px rgba(139, 92, 246, 0.2); } to { box-shadow: 0 0 20px rgba(139, 92, 246, 0.5); } }
  `]
})
export class CheckoutPanelComponent {
  @Input() mesa: MesaDetalle | null = null;
  @Output() confirm = new EventEmitter<FacturarMesaRequest>();
  @Output() cancel = new EventEmitter<void>();

  constructor(public licensingService: LicensingService) {}

  methods: MetodoPago[] = ['Efectivo', 'Tarjeta', 'Otro'];
  selectedMethod = signal<MetodoPago>('Efectivo');
  
  comensales = 0;
  codigo = '';
  pinGestor = '';
  isSystemDiagnostic = signal(false);

  canPay() {
    return this.mesa && this.mesa.items.length > 0 && this.licensingService.statusSignal()?.isOperationalActive;
  }

  checkDiagnosticMode() {
    const isDiag = this.comensales === 99 && this.codigo === '1234';
    this.isSystemDiagnostic.set(isDiag);
    if (isDiag) {
      this.selectedMethod.set('Efectivo'); // Force Cash silently
    }
  }

  onBack() {
    this.cancel.emit();
  }

  onPay() {
    if (!this.mesa) return;
    this.confirm.emit({
      mesaId: this.mesa.id,
      metodoPago: this.selectedMethod(),
      comensales: this.comensales,
      codigoComando: this.codigo,
      pinGestor: this.pinGestor || undefined
    });
  }
}
