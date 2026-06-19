import { Component, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { BusinessProfileService } from '../../core/services/business-profile.service';
import { UpdateBusinessProfileRequest } from '../../core/models/business-profile.model';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [CommonModule, FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="settings-container">
      <!-- Header -->
      <header class="settings-header">
        <div class="header-icon">
          <svg xmlns="http://www.w3.org/2000/svg" width="28" height="28" viewBox="0 0 24 24" fill="none"
               stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
            <path d="M12 20h9"/>
            <path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/>
          </svg>
        </div>
        <div>
          <h1 class="header-title">Configuración del Establecimiento</h1>
          <p class="header-subtitle">Datos fiscales y configuración de facturación — VeriFactu</p>
        </div>
      </header>

      <!-- Loading State -->
      <div *ngIf="profileService.loading()" class="loading-bar">
        <div class="loading-bar-inner"></div>
      </div>

      <!-- Error Message -->
      <div *ngIf="profileService.error()" class="error-banner" id="settings-error-banner">
        <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none"
             stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <circle cx="12" cy="12" r="10"/>
          <line x1="15" y1="9" x2="9" y2="15"/>
          <line x1="9" y1="9" x2="15" y2="15"/>
        </svg>
        <span>{{ profileService.error() }}</span>
      </div>

      <!-- Success Message -->
      <div *ngIf="showSuccess()" class="success-banner" id="settings-success-banner">
        <svg xmlns="http://www.w3.org/2000/svg" width="18" height="18" viewBox="0 0 24 24" fill="none"
             stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M22 11.08V12a10 10 0 1 1-5.93-9.14"/>
          <polyline points="22 4 12 14.01 9 11.01"/>
        </svg>
        <span>Perfil fiscal guardado correctamente</span>
      </div>

      <!-- Form -->
      <form (ngSubmit)="onSubmit()" class="settings-form" id="settings-fiscal-form">

        <!-- Sección: Identidad Fiscal -->
        <section class="form-section">
          <div class="section-header">
            <div class="section-icon identity-icon">
              <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none"
                   stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <rect x="2" y="7" width="20" height="14" rx="2" ry="2"/>
                <path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"/>
              </svg>
            </div>
            <h2>Identidad Fiscal</h2>
          </div>

          <div class="form-grid">
            <div class="form-group full-width">
              <label for="razonSocial">Razón Social *</label>
              <input type="text" id="razonSocial" [(ngModel)]="form.razonSocial" name="razonSocial"
                     placeholder="Restaurante La Gran Vía S.L." required />
            </div>

            <div class="form-group">
              <label for="cifNif">CIF / NIF *</label>
              <input type="text" id="cifNif" [(ngModel)]="form.cifNif" name="cifNif"
                     placeholder="B12345678" required
                     [class.input-error]="cifNifError()"
                     (blur)="validateCifNif()" />
              <span *ngIf="cifNifError()" class="field-error">{{ cifNifError() }}</span>
            </div>

            <div class="form-group">
              <label for="pais">País *</label>
              <input type="text" id="pais" [(ngModel)]="form.pais" name="pais"
                     placeholder="España" required />
            </div>
          </div>
        </section>

        <!-- Sección: Dirección Fiscal -->
        <section class="form-section">
          <div class="section-header">
            <div class="section-icon address-icon">
              <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none"
                   stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"/>
                <circle cx="12" cy="10" r="3"/>
              </svg>
            </div>
            <h2>Dirección Fiscal</h2>
          </div>

          <div class="form-grid">
            <div class="form-group full-width">
              <label for="direccionFiscal">Dirección *</label>
              <input type="text" id="direccionFiscal" [(ngModel)]="form.direccionFiscal" name="direccionFiscal"
                     placeholder="Calle Gran Vía, 42" required />
            </div>

            <div class="form-group">
              <label for="codigoPostal">Código Postal *</label>
              <input type="text" id="codigoPostal" [(ngModel)]="form.codigoPostal" name="codigoPostal"
                     placeholder="28013" required maxlength="5" />
            </div>

            <div class="form-group">
              <label for="ciudad">Ciudad *</label>
              <input type="text" id="ciudad" [(ngModel)]="form.ciudad" name="ciudad"
                     placeholder="Madrid" required />
            </div>

            <div class="form-group">
              <label for="provincia">Provincia *</label>
              <input type="text" id="provincia" [(ngModel)]="form.provincia" name="provincia"
                     placeholder="Madrid" required />
            </div>
          </div>
        </section>

        <!-- Sección: Configuración de Facturación -->
        <section class="form-section">
          <div class="section-header">
            <div class="section-icon billing-icon">
              <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 24 24" fill="none"
                   stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                <rect x="1" y="4" width="22" height="16" rx="2" ry="2"/>
                <line x1="1" y1="10" x2="23" y2="10"/>
              </svg>
            </div>
            <h2>Configuración de Facturación</h2>
          </div>

          <div class="form-grid">
            <div class="form-group">
              <label for="serieFactura">Serie de Factura *</label>
              <input type="text" id="serieFactura" [(ngModel)]="form.serieFactura" name="serieFactura"
                     placeholder="F2026-" required />
              <span class="field-hint">Ej: F2026- → F2026-00001</span>
            </div>

            <div class="form-group">
              <label for="serieFacturaSimplificada">Serie Simplificada *</label>
              <input type="text" id="serieFacturaSimplificada" [(ngModel)]="form.serieFacturaSimplificada"
                     name="serieFacturaSimplificada" placeholder="FS2026-" required />
              <span class="field-hint">Tickets bajo 400€</span>
            </div>

            <div class="form-group">
              <label for="ivaPorDefecto">IVA por Defecto (%) *</label>
              <input type="number" id="ivaPorDefecto" [(ngModel)]="form.ivaPorDefecto" name="ivaPorDefecto"
                     placeholder="10" required min="0" max="100" step="0.01" />
              <span class="field-hint">10% hostelería · 4% superreducido · 21% general</span>
            </div>
          </div>
        </section>

        <!-- VeriFactu Badge -->
        <div class="verifactu-badge">
          <div class="badge-icon">
            <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none"
                 stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
              <path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/>
            </svg>
          </div>
          <div class="badge-text">
            <strong>Cumplimiento VeriFactu</strong>
            <span>Los datos fiscales se estampan automáticamente en cada factura con encadenamiento de hashes SHA-256 y código QR de cotejo AEAT.</span>
          </div>
        </div>

        <!-- Submit -->
        <div class="form-actions">
          <a href="/pos" class="btn-secondary" id="settings-cancel-btn">Volver al POS</a>
          <button type="submit" class="btn-primary" id="settings-save-btn"
                  [disabled]="profileService.loading()">
            <span *ngIf="!profileService.loading()">Guardar Configuración</span>
            <span *ngIf="profileService.loading()" class="btn-loading">
              <span class="spinner"></span> Guardando...
            </span>
          </button>
        </div>
      </form>
    </div>
  `,
  styleUrl: './settings.component.css'
})
export class SettingsComponent implements OnInit {
  form: UpdateBusinessProfileRequest = {
    razonSocial: '',
    cifNif: '',
    direccionFiscal: '',
    codigoPostal: '',
    ciudad: '',
    provincia: '',
    pais: 'España',
    serieFactura: 'F2026-',
    serieFacturaSimplificada: 'FS2026-',
    ivaPorDefecto: 10
  };

  showSuccess = signal(false);
  cifNifError = signal<string | null>(null);

  constructor(public profileService: BusinessProfileService) {}

  ngOnInit() {
    this.profileService.get().subscribe(profile => {
      if (profile) {
        this.form = { ...profile };
      }
    });
  }

  validateCifNif() {
    const cleaned = this.form.cifNif.trim().toUpperCase().replace(/[-\s]/g, '');
    const regex = /^([0-9]{8}[A-Z]|[ABCDEFGHJKLMNPQRSUVW][0-9]{7}[0-9A-J]|[XYZ][0-9]{7}[A-Z])$/i;

    if (!cleaned) {
      this.cifNifError.set('El CIF/NIF es obligatorio');
    } else if (!regex.test(cleaned)) {
      this.cifNifError.set('Formato inválido. Ej: B12345678, 12345678Z, X1234567L');
    } else {
      this.cifNifError.set(null);
    }
  }

  onSubmit() {
    this.validateCifNif();
    if (this.cifNifError()) return;

    this.showSuccess.set(false);
    this.profileService.update(this.form).subscribe(result => {
      if (result) {
        this.showSuccess.set(true);
        setTimeout(() => this.showSuccess.set(false), 4000);
      }
    });
  }
}
