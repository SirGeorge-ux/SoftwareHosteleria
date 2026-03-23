import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { CategoriaConProductos, Producto } from '../../../../core/models/producto.model';

@Component({
  selector: 'app-product-grid',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (loading) {
      <div class="grid-loading">
        <div class="loading-skeleton">
          @for (i of [1,2,3,4]; track i) {
            <div class="skeleton-section animate-fade-in">
              <div class="skeleton-header"></div>
              <div class="skeleton-buttons">
                @for (j of [1,2,3,4,5,6]; track j) {
                  <div class="skeleton-btn"></div>
                }
              </div>
            </div>
          }
        </div>
      </div>
    } @else {
      <div class="categories-grid">
        @for (cat of catalogo; track cat.id) {
          <section class="category-section animate-fade-in">
            <!-- Category Header -->
            <div class="category-header" [style.background]="cat.colorHex">
              <span class="category-name">{{ cat.nombre }}</span>
              <span class="category-count">{{ cat.productos.length }}</span>
            </div>

            <!-- Products Grid -->
            <div class="products-grid">
              @for (prod of cat.productos; track prod.id) {
                <button
                  class="product-btn"
                  [style.--cat-color]="cat.colorHex"
                  (click)="productoClick.emit(prod)"
                  [title]="prod.nombre + ' — ' + (prod.precio | currency:'EUR':'symbol':'1.2-2')"
                >
                  <span class="product-name truncate">{{ prod.nombre }}</span>
                  <span class="product-price">{{ prod.precio | currency:'EUR':'symbol':'1.2-2' }}</span>
                </button>
              }

              <!-- "Más artículos" button if more than 8 -->
              @if (cat.productos.length > 8) {
                <button class="product-btn more-btn" [style.--cat-color]="cat.colorHex">
                  <span class="product-name">Más artículos</span>
                  <span class="more-icon">→</span>
                </button>
              }
            </div>
          </section>
        }
      </div>
    }
  `,
  styleUrl: './product-grid.component.css'
})
export class ProductGridComponent {
  @Input() catalogo: CategoriaConProductos[] = [];
  @Input() loading = false;
  @Output() productoClick = new EventEmitter<Producto>();
}
