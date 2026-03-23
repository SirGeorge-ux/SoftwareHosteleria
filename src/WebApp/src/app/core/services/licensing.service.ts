import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { environment } from '../../../environments/environment';
import { Observable, tap, catchError, of } from 'rxjs';

export interface LicenseStatus {
  type: number;
  contractedHours: number;
  isActive: boolean;
  isOperationalActive: boolean;
  schedules: any[];
}

@Injectable({
  providedIn: 'root'
})
export class LicensingService {
  private apiUrl = `${environment.apiUrl}/licensing`;
  
  // Señal reactiva para exponer el estado a toda la aplicación
  public statusSignal = signal<LicenseStatus | null>(null);

  constructor(private http: HttpClient) { }

  public fetchStatus(): Observable<LicenseStatus | null> {
    return this.http.get<LicenseStatus>(`${this.apiUrl}/status`).pipe(
      tap(status => this.statusSignal.set(status)),
      catchError(err => {
        console.error('Error fetching license status', err);
        return of(null);
      })
    );
  }
}
