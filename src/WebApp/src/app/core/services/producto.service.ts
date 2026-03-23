import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { CategoriaConProductos, Categoria, FranjaHoraria } from '../models/producto.model';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class ProductoService {
  private readonly apiUrl = `${environment.apiUrl}/productos`;

  constructor(private http: HttpClient) {}

  getCatalogo(franja?: FranjaHoraria): Observable<CategoriaConProductos[]> {
    let params = new HttpParams();
    if (franja) {
      params = params.set('franja', franja);
    }
    return this.http.get<CategoriaConProductos[]>(`${this.apiUrl}/catalogo`, { params });
  }

  getCategorias(): Observable<Categoria[]> {
    return this.http.get<Categoria[]>(`${this.apiUrl}/categorias`);
  }
}
