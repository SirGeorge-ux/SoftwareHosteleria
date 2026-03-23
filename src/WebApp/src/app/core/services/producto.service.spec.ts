import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ProductoService } from './producto.service';
import { environment } from '../../../environments/environment';
import { CategoriaConProductos } from '../models/producto.model';

describe('ProductoService', () => {
  let service: ProductoService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/productos`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [ProductoService]
    });
    service = TestBed.inject(ProductoService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('getCatalogo', () => {
    const mockCatalogo: CategoriaConProductos[] = [
      {
        id: 'cat-1', nombre: 'Cervezas', colorHex: '#FFA500', orden: 1,
        productos: [
          { id: 'p-1', nombre: 'Caña', precio: 1.50, franjaDisponible: null, orden: 1, activo: true, codigoCorto: 'CA', categoriaId: 'cat-1', categoriaNombre: 'Cervezas' }
        ]
      }
    ];

    it('should fetch catalogo without franja param', () => {
      service.getCatalogo().subscribe(data => {
        expect(data).toEqual(mockCatalogo);
        expect(data.length).toBe(1);
      });

      const req = httpMock.expectOne(`${apiUrl}/catalogo`);
      expect(req.request.method).toBe('GET');
      expect(req.request.params.has('franja')).toBeFalse();
      req.flush(mockCatalogo);
    });

    it('should pass franja as query param when provided', () => {
      service.getCatalogo('Noche').subscribe();

      const req = httpMock.expectOne(r => r.url === `${apiUrl}/catalogo`);
      expect(req.request.params.get('franja')).toBe('Noche');
      req.flush([]);
    });

    it('should pass Dia franja', () => {
      service.getCatalogo('Dia').subscribe();

      const req = httpMock.expectOne(r => r.url === `${apiUrl}/catalogo`);
      expect(req.request.params.get('franja')).toBe('Dia');
      req.flush([]);
    });
  });

  describe('getCategorias', () => {
    it('should fetch categorias list', () => {
      const mockCategorias = [
        { id: 'cat-1', nombre: 'Cervezas', colorHex: '#FFA500', orden: 1, franjaDisponible: null, activa: true }
      ];

      service.getCategorias().subscribe(data => {
        expect(data.length).toBe(1);
        expect(data[0].nombre).toBe('Cervezas');
      });

      const req = httpMock.expectOne(`${apiUrl}/categorias`);
      expect(req.request.method).toBe('GET');
      req.flush(mockCategorias);
    });
  });
});
