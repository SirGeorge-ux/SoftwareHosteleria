import { Component, OnInit, signal, computed, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { OrderCardComponent } from './components/order-card/order-card.component';
import { ComandaService, Comanda } from '../../core/services/comanda.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-kitchen',
  standalone: true,
  imports: [CommonModule, OrderCardComponent],
  template: `
    <div class="kds-layout">
      <!-- Header -->
      <header class="kds-header">
        <div class="header-title">
          <span class="fire-icon">🔥</span>
          <h1>Kitchen Display System</h1>
        </div>
        
        <div class="header-filters">
          <button class="filter-btn" [class.active]="filter() === 'Todas'" (click)="filter.set('Todas')">
            Todas ({{ comandas().length }})
          </button>
          <button class="filter-btn" [class.active]="filter() === 'Pendientes'" (click)="filter.set('Pendientes')">
            Pendientes ({{ pendCount() }})
          </button>
          <button class="filter-btn" [class.active]="filter() === 'EnPreparacion'" (click)="filter.set('EnPreparacion')">
            Preparando ({{ prepCount() }})
          </button>
        </div>

        <button class="volver-btn" (click)="goToPos()">
          Volver al POS
        </button>
      </header>

      <!-- Grid -->
      <main class="kds-grid">
        @if (loading()) {
          <div class="kds-loading">Cargando comandas...</div>
        } @else if (filteredComandas().length === 0) {
          <div class="kds-empty">
            <span class="empty-icon">🍳</span>
            <span class="empty-text">No hay comandas activas</span>
          </div>
        } @else {
          <div class="cards-container">
            @for (comanda of filteredComandas(); track comanda.id) {
              <div class="card-wrapper animate-slide-up">
                <app-order-card 
                  [comanda]="comanda" 
                  (preparar)="onPreparar($event)"
                  (terminar)="onTerminar($event)"
                />
              </div>
            }
          </div>
        }
      </main>
    </div>
  `,
  styleUrl: './kitchen.component.css'
})
export class KitchenComponent implements OnInit, OnDestroy {
  comandas = signal<Comanda[]>([]);
  loading = signal(true);
  filter = signal<'Todas' | 'Pendientes' | 'EnPreparacion'>('Todas');
  
  pendCount = computed(() => this.comandas().filter(c => c.estado === 'Pendiente').length);
  prepCount = computed(() => this.comandas().filter(c => c.estado === 'EnPreparacion').length);
  filteredComandas = computed(() => {
    const all = this.comandas();
    const f = this.filter();
    if (f === 'Pendientes') return all.filter(c => c.estado === 'Pendiente');
    if (f === 'EnPreparacion') return all.filter(c => c.estado === 'EnPreparacion');
    return all;
  });

  // Polling logic for MVP (Phase 1)
  private pollingTimer: ReturnType<typeof setInterval> | null = null;

  constructor(
    private comandaService: ComandaService,
    private router: Router
  ) {}

  ngOnInit() {
    this.cargarComandas();
    // Poll every 5s to keep UI updated (Phase 4 will add SignalR)
    this.pollingTimer = setInterval(() => this.cargarComandas(false), 5000);
  }

  ngOnDestroy() {
    if (this.pollingTimer) {
      clearInterval(this.pollingTimer);
    }
  }

  cargarComandas(showLoader = true) {
    if (showLoader) this.loading.set(true);
    this.comandaService.getActivas().subscribe({
      next: (data) => {
        this.comandas.set(data);
        if (showLoader) this.loading.set(false);
      },
      error: () => {
        if (showLoader) this.loading.set(false);
      }
    });
  }

  onPreparar(id: string) {
    this.comandaService.preparar(id).subscribe(() => this.cargarComandas(false));
  }

  onTerminar(id: string) {
    this.comandaService.terminar(id).subscribe(() => this.cargarComandas(false));
  }

  goToPos() {
    this.router.navigate(['/pos']);
  }
}

