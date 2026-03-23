import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { EstadoComanda } from '../models/producto.model';
import { environment } from '../../../environments/environment';

export interface ComandaItem {
  id: string;
  productoNombre: string;
  cantidad: number;
  notas: string | null;
}

export interface Comanda {
  id: string;
  mesaId: string;
  mesaNumero: number;
  estado: EstadoComanda;
  horaCreacion: string;
  horaPreparacion: string | null;
  horaTerminada: string | null;
  items: ComandaItem[];
}

export interface EnviarComandaRequest {
  mesaId: string;
  empleadoId?: string;
}

@Injectable({ providedIn: 'root' })
export class ComandaService {
  private readonly apiUrl = `${environment.apiUrl}/comandas`;

  constructor(private http: HttpClient) {}

  getActivas(): Observable<Comanda[]> {
    return this.http.get<Comanda[]>(`${this.apiUrl}/activas`);
  }

  enviar(request: EnviarComandaRequest): Observable<Comanda> {
    return this.http.post<Comanda>(`${this.apiUrl}/enviar`, request);
  }

  preparar(id: string): Observable<Comanda> {
    return this.http.post<Comanda>(`${this.apiUrl}/${id}/preparar`, {});
  }

  terminar(id: string): Observable<Comanda> {
    return this.http.post<Comanda>(`${this.apiUrl}/${id}/terminar`, {});
  }
}
