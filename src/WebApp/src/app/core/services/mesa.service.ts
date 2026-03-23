import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Mesa, MesaDetalle, AbrirMesaRequest, AgregarProductoRequest, FacturarMesaRequest, TicketDto } from '../models/mesa.model';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class MesaService {
  private readonly apiUrl = `${environment.apiUrl}/mesas`;

  constructor(private http: HttpClient) {}

  getAll(): Observable<Mesa[]> {
    return this.http.get<Mesa[]>(this.apiUrl);
  }

  getDetalle(id: string): Observable<MesaDetalle> {
    return this.http.get<MesaDetalle>(`${this.apiUrl}/${id}`);
  }

  abrir(request: AbrirMesaRequest): Observable<Mesa> {
    return this.http.post<Mesa>(`${this.apiUrl}/abrir`, request);
  }

  agregarProducto(request: AgregarProductoRequest): Observable<MesaDetalle> {
    return this.http.post<MesaDetalle>(`${this.apiUrl}/agregar-producto`, request);
  }

  cerrar(id: string): Observable<Mesa> {
    return this.http.post<Mesa>(`${this.apiUrl}/${id}/cerrar`, {});
  }

  facturar(request: FacturarMesaRequest): Observable<TicketDto | null> {
    return this.http.post<TicketDto | null>(`${this.apiUrl}/facturar`, request);
  }

  liberar(id: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${id}/liberar`, {});
  }
}
