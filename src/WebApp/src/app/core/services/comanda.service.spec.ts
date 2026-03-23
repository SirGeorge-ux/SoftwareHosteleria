import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule, HttpTestingController } from '@angular/common/http/testing';
import { ComandaService, Comanda, EnviarComandaRequest } from './comanda.service';
import { environment } from '../../../environments/environment';

describe('ComandaService', () => {
  let service: ComandaService;
  let httpMock: HttpTestingController;
  const apiUrl = `${environment.apiUrl}/comandas`;

  const mockComanda: Comanda = {
    id: 'cmd-1', mesaId: 'mesa-1', mesaNumero: 1, estado: 'Pendiente',
    horaCreacion: '2026-03-20T12:00:00Z', horaPreparacion: null, horaTerminada: null,
    items: [
      { id: 'ci-1', productoNombre: 'Caña', cantidad: 2, notas: null }
    ]
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [HttpClientTestingModule],
      providers: [ComandaService]
    });
    service = TestBed.inject(ComandaService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  describe('getActivas', () => {
    it('should GET active comandas', () => {
      service.getActivas().subscribe(data => {
        expect(data.length).toBe(1);
        expect(data[0].estado).toBe('Pendiente');
      });

      const req = httpMock.expectOne(`${apiUrl}/activas`);
      expect(req.request.method).toBe('GET');
      req.flush([mockComanda]);
    });

    it('should return empty array when no comandas', () => {
      service.getActivas().subscribe(data => {
        expect(data.length).toBe(0);
      });

      const req = httpMock.expectOne(`${apiUrl}/activas`);
      req.flush([]);
    });
  });

  describe('enviar', () => {
    it('should POST enviar with mesaId', () => {
      const request: EnviarComandaRequest = { mesaId: 'mesa-1' };

      service.enviar(request).subscribe(data => {
        expect(data.mesaId).toBe('mesa-1');
      });

      const req = httpMock.expectOne(`${apiUrl}/enviar`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(request);
      req.flush(mockComanda);
    });

    it('should include optional empleadoId', () => {
      const request: EnviarComandaRequest = { mesaId: 'mesa-1', empleadoId: 'emp-1' };

      service.enviar(request).subscribe();

      const req = httpMock.expectOne(`${apiUrl}/enviar`);
      expect(req.request.body.empleadoId).toBe('emp-1');
      req.flush(mockComanda);
    });
  });

  describe('preparar', () => {
    it('should POST preparar by id', () => {
      const prepared: Comanda = { ...mockComanda, estado: 'EnPreparacion', horaPreparacion: '2026-03-20T12:05:00Z' };

      service.preparar('cmd-1').subscribe(data => {
        expect(data.estado).toBe('EnPreparacion');
        expect(data.horaPreparacion).toBeTruthy();
      });

      const req = httpMock.expectOne(`${apiUrl}/cmd-1/preparar`);
      expect(req.request.method).toBe('POST');
      req.flush(prepared);
    });
  });

  describe('terminar', () => {
    it('should POST terminar by id', () => {
      const finished: Comanda = { ...mockComanda, estado: 'Terminada', horaTerminada: '2026-03-20T12:15:00Z' };

      service.terminar('cmd-1').subscribe(data => {
        expect(data.estado).toBe('Terminada');
        expect(data.horaTerminada).toBeTruthy();
      });

      const req = httpMock.expectOne(`${apiUrl}/cmd-1/terminar`);
      expect(req.request.method).toBe('POST');
      req.flush(finished);
    });
  });
});
