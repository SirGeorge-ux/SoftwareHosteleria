import { ComponentFixture, TestBed, fakeAsync, tick } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { PosComponent } from './pos.component';
import { ProductoService } from '../../core/services/producto.service';
import { MesaService } from '../../core/services/mesa.service';
import { ComandaService } from '../../core/services/comanda.service';
import { of, throwError } from 'rxjs';
import { CategoriaConProductos, Producto } from '../../core/models/producto.model';
import { Mesa, MesaDetalle } from '../../core/models/mesa.model';

describe('PosComponent', () => {
  let component: PosComponent;
  let fixture: ComponentFixture<PosComponent>;
  let productoService: jasmine.SpyObj<ProductoService>;
  let mesaService: jasmine.SpyObj<MesaService>;
  let comandaService: jasmine.SpyObj<ComandaService>;

  const mockCatalogo: CategoriaConProductos[] = [
    {
      id: 'cat-1', nombre: 'Cervezas', colorHex: '#FFA500', orden: 1,
      productos: [
        { id: 'p-1', nombre: 'Caña', precio: 1.50, franjaDisponible: null, orden: 1, activo: true, codigoCorto: 'CA', categoriaId: 'cat-1', categoriaNombre: 'Cervezas' }
      ]
    }
  ];

  const mockMesas: Mesa[] = [
    { id: 'mesa-1', numero: 1, nombre: 'T1', estado: 'Libre', comensales: 0, horaApertura: null, nombreEmpleado: null, totalActual: 0, totalItems: 0, isSystemDiagnostic: false },
    { id: 'mesa-2', numero: 2, nombre: 'T2', estado: 'Ocupada', comensales: 4, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Juan', totalActual: 10, totalItems: 2, isSystemDiagnostic: false }
  ];

  const mockDetalle: MesaDetalle = {
    id: 'mesa-2', numero: 2, nombre: 'T2', estado: 'Ocupada',
    comensales: 4, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Juan',
    isSystemDiagnostic: false, total: 10,
    items: [
      { id: 'i-1', productoId: 'p-1', nombreProducto: 'Caña', cantidad: 2, precioUnitario: 1.50, subtotal: 3.00, enviadoACocina: false, esInvitacion: false, notas: null, horaPedido: '2026-03-20T12:05:00Z' }
    ]
  };

  beforeEach(async () => {
    const productoSpy = jasmine.createSpyObj('ProductoService', ['getCatalogo']);
    const mesaSpy = jasmine.createSpyObj('MesaService', ['getAll', 'getDetalle', 'agregarProducto', 'cerrar', 'liberar']);
    const comandaSpy = jasmine.createSpyObj('ComandaService', ['enviar']);

    productoSpy.getCatalogo.and.returnValue(of(mockCatalogo));
    mesaSpy.getAll.and.returnValue(of(mockMesas));
    mesaSpy.getDetalle.and.returnValue(of(mockDetalle));

    await TestBed.configureTestingModule({
      imports: [PosComponent, HttpClientTestingModule],
      providers: [
        { provide: ProductoService, useValue: productoSpy },
        { provide: MesaService, useValue: mesaSpy },
        { provide: ComandaService, useValue: comandaSpy }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(PosComponent);
    component = fixture.componentInstance;
    productoService = TestBed.inject(ProductoService) as jasmine.SpyObj<ProductoService>;
    mesaService = TestBed.inject(MesaService) as jasmine.SpyObj<MesaService>;
    comandaService = TestBed.inject(ComandaService) as jasmine.SpyObj<ComandaService>;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load catalogo and mesas on init', () => {
    fixture.detectChanges(); // triggers ngOnInit

    expect(productoService.getCatalogo).toHaveBeenCalled();
    expect(mesaService.getAll).toHaveBeenCalled();
    expect(component.catalogo().length).toBe(1);
    expect(component.mesas().length).toBe(2);
    expect(component.loadingCatalogo()).toBeFalse();
  });

  it('should set loadingCatalogo to false on error', () => {
    productoService.getCatalogo.and.returnValue(throwError(() => new Error('fail')));

    fixture.detectChanges();

    expect(component.loadingCatalogo()).toBeFalse();
  });

  it('should select mesa and load detalle when mesa is occupied', () => {
    fixture.detectChanges();

    component.onMesaSeleccionada(mockMesas[1]);

    expect(component.mesaActiva()).toEqual(mockMesas[1]);
    expect(mesaService.getDetalle).toHaveBeenCalledWith('mesa-2');
    expect(component.mesaDetalle()).toEqual(mockDetalle);
  });

  it('should clear detalle when selecting a libre mesa', () => {
    fixture.detectChanges();
    component.mesaDetalle.set(mockDetalle); // simulate previous selection

    component.onMesaSeleccionada(mockMesas[0]);

    expect(component.mesaActiva()).toEqual(mockMesas[0]);
    expect(component.mesaDetalle()).toBeNull();
  });

  it('should add product when mesa is occupied', () => {
    const updatedDetalle: MesaDetalle = { ...mockDetalle, total: 11.50 };
    mesaService.agregarProducto.and.returnValue(of(updatedDetalle));

    fixture.detectChanges();
    component.mesaActiva.set(mockMesas[1]);

    const producto: Producto = mockCatalogo[0].productos[0];
    component.onProductoClick(producto);

    expect(mesaService.agregarProducto).toHaveBeenCalledWith({
      mesaId: 'mesa-2', productoId: 'p-1', cantidad: 1
    });
    expect(component.mesaDetalle()).toEqual(updatedDetalle);
  });

  it('should NOT add product without active mesa', () => {
    fixture.detectChanges();
    component.mesaActiva.set(null);

    component.onProductoClick(mockCatalogo[0].productos[0]);

    expect(mesaService.agregarProducto).not.toHaveBeenCalled();
  });

  it('should NOT add product when mesa is Libre', () => {
    fixture.detectChanges();
    component.mesaActiva.set(mockMesas[0]); // Libre

    component.onProductoClick(mockCatalogo[0].productos[0]);

    expect(mesaService.agregarProducto).not.toHaveBeenCalled();
  });

  it('should send comanda to kitchen', () => {
    const mockComanda = { id: 'cmd-1', mesaId: 'mesa-2', mesaNumero: 2, estado: 'Pendiente' as const, horaCreacion: '', horaPreparacion: null, horaTerminada: null, items: [] };
    comandaService.enviar.and.returnValue(of(mockComanda));

    fixture.detectChanges();
    component.mesaActiva.set(mockMesas[1]);

    spyOn(window, 'alert'); // suppress alert
    component.onEnviar();

    expect(comandaService.enviar).toHaveBeenCalledWith({ mesaId: 'mesa-2' });
  });

  it('should cerrar mesa and reset state', () => {
    mesaService.cerrar.and.returnValue(of(mockMesas[1]));

    fixture.detectChanges();
    component.mesaActiva.set(mockMesas[1]);
    component.mesaDetalle.set(mockDetalle);

    component.onCerrar();

    expect(mesaService.cerrar).toHaveBeenCalledWith('mesa-2');
    expect(component.mesaActiva()).toBeNull();
    expect(component.mesaDetalle()).toBeNull();
  });

  it('should liberar mesa and reset state', () => {
    mesaService.liberar.and.returnValue(of(void 0));

    fixture.detectChanges();
    component.mesaActiva.set(mockMesas[1]);

    component.onLiberar();

    expect(mesaService.liberar).toHaveBeenCalledWith('mesa-2');
    expect(component.mesaActiva()).toBeNull();
    expect(component.mesaDetalle()).toBeNull();
  });
});
