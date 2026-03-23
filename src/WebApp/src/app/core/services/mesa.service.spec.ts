import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { MesaService } from './mesa.service';
import { environment } from '../../../environments/environment';
import { Mesa, MesaDetalle, AbrirMesaRequest, AgregarProductoRequest } from '../models/mesa.model';

describe('MesaService', () => {
  let service: MesaService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/mesas`;

  const mockMesa: Mesa = {
    id: 'mesa-1', numero: 1, nombre: 'Terraza 1', estado: 'Libre',
    comensales: 0, horaApertura: null, nombreEmpleado: null,
    totalActual: 0, totalItems: 0, isGhostMode: false
  };

  const mockMesaOcupada: Mesa = {
    ...mockMesa, id: 'mesa-2', numero: 2, estado: 'Ocupada',
    comensales: 4, horaApertura: '2026-03-20T12:00:00Z', totalActual: 15.50
  };

  const mockDetalle: MesaDetalle = {
    id: 'mesa-2', numero: 2, nombre: 'Terraza 2', estado: 'Ocupada',
    comensales: 4, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Juan',
    isGhostMode: false, total: 15.50,
    items: [
      { id: 'item-1', productoId: 'p-1', nombreProducto: 'Caña', cantidad: 2, precioUnitario: 1.50, subtotal: 3.00, enviadoACocina: false, esInvitacion: false, notas: null, horaPedido: '2026-03-20T12:05:00Z' }
    ]
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [MesaService]
    });
    service = TestBed.inject(MesaService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('getAll', () => {
    it('should return all mesas', () => {
      service.getAll().subscribe(data => {
        expect(data.length).toBe(2);
        expect(data[0].estado).toBe('Libre');
        expect(data[1].estado).toBe('Ocupada');
      });

      const req = httpMock.expectOne(apiUrl);
      expect(req.request.method).toBe('GET');
      req.flush([mockMesa, mockMesaOcupada]);
    });
  });

  describe('getDetalle', () => {
    it('should fetch mesa detail by id', () => {
      service.getDetalle('mesa-2').subscribe(data => {
        expect(data.numero).toBe(2);
        expect(data.items.length).toBe(1);
        expect(data.total).toBe(15.50);
      });

      const req = httpMock.expectOne(`${apiUrl}/mesa-2`);
      expect(req.request.method).toBe('GET');
      req.flush(mockDetalle);
    });
  });

  describe('abrir', () => {
    it('should POST abrir request and return mesa', () => {
      const request: AbrirMesaRequest = { numero: 1, comensales: 2 };
      const openedMesa: Mesa = { ...mockMesa, estado: 'Ocupada', comensales: 2 };

      service.abrir(request).subscribe(data => {
        expect(data.estado).toBe('Ocupada');
        expect(data.comensales).toBe(2);
      });

      const req = httpMock.expectOne(`${apiUrl}/abrir`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(request);
      req.flush(openedMesa);
    });
  });

  describe('agregarProducto', () => {
    it('should POST and return updated mesa detail', () => {
      const request: AgregarProductoRequest = { mesaId: 'mesa-2', productoId: 'p-1', cantidad: 1 };

      service.agregarProducto(request).subscribe(data => {
        expect(data.items.length).toBeGreaterThan(0);
      });

      const req = httpMock.expectOne(`${apiUrl}/agregar-producto`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(request);
      req.flush(mockDetalle);
    });
  });

  describe('cerrar', () => {
    it('should POST cerrar and return mesa', () => {
      const closedMesa: Mesa = { ...mockMesaOcupada, estado: 'Cerrada' };

      service.cerrar('mesa-2').subscribe(data => {
        expect(data.estado).toBe('Cerrada');
      });

      const req = httpMock.expectOne(`${apiUrl}/mesa-2/cerrar`);
      expect(req.request.method).toBe('POST');
      req.flush(closedMesa);
    });
  });

  describe('liberar', () => {
    it('should POST liberar', () => {
      service.liberar('mesa-2').subscribe();

      const req = httpMock.expectOne(`${apiUrl}/mesa-2/liberar`);
      expect(req.request.method).toBe('POST');
      req.flush(null);
    });
  });
});
