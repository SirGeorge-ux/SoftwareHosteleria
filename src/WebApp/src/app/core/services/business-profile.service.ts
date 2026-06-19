import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, catchError, of } from 'rxjs';
import { BusinessProfile, UpdateBusinessProfileRequest } from '../models/business-profile.model';
import { environment } from '../../../environments/environment';

/**
 * Servicio Angular para la gestión del perfil fiscal del establecimiento.
 * Usa Signals para estado reactivo (Angular 18 — Signals-First).
 * Los datos de este servicio pertenecen exclusivamente al Stream A (Legal).
 */
@Injectable({ providedIn: 'root' })
export class BusinessProfileService {
  private readonly apiUrl = `${environment.apiUrl}/business-profile`;

  /** Signal reactiva con el perfil fiscal actual del tenant. */
  public profileSignal = signal<BusinessProfile | null>(null);

  /** Signal para indicar que se está cargando. */
  public loading = signal(false);

  /** Signal para mensajes de error. */
  public error = signal<string | null>(null);

  constructor(private http: HttpClient) {}

  /**
   * Obtiene el perfil fiscal del tenant actual.
   * Actualiza el signal reactivo automáticamente.
   */
  get(): Observable<BusinessProfile | null> {
    this.loading.set(true);
    this.error.set(null);
    return this.http.get<BusinessProfile>(this.apiUrl).pipe(
      tap(profile => {
        this.profileSignal.set(profile);
        this.loading.set(false);
      }),
      catchError(err => {
        this.loading.set(false);
        if (err.status === 404) {
          // Perfil no configurado aún — no es un error
          this.profileSignal.set(null);
          return of(null);
        }
        this.error.set(err.error?.error || 'Error al cargar el perfil fiscal');
        return of(null);
      })
    );
  }

  /**
   * Crea o actualiza el perfil fiscal del tenant actual.
   * Actualiza el signal reactivo tras guardar correctamente.
   */
  update(request: UpdateBusinessProfileRequest): Observable<BusinessProfile | null> {
    this.loading.set(true);
    this.error.set(null);
    return this.http.put<BusinessProfile>(this.apiUrl, request).pipe(
      tap(profile => {
        this.profileSignal.set(profile);
        this.loading.set(false);
      }),
      catchError(err => {
        this.loading.set(false);
        this.error.set(err.error?.error || 'Error al guardar el perfil fiscal');
        return of(null);
      })
    );
  }
}
