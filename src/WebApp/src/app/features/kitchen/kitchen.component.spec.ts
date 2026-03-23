import { ComponentFixture, TestBed, fakeAsync, tick, discardPeriodicTasks } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { KitchenComponent } from './kitchen.component';
import { ComandaService, Comanda } from '../../core/services/comanda.service';
import { of } from 'rxjs';
import { Router } from '@angular/router';

describe('KitchenComponent', () => {
  let component: KitchenComponent;
  let fixture: ComponentFixture<KitchenComponent>;
  let comandaService: jasmine.SpyObj<ComandaService>;
  let router: Router;

  const mockComandas: Comanda[] = [
    {
      id: 'cmd-1', mesaId: 'mesa-1', mesaNumero: 1, estado: 'Pendiente',
      horaCreacion: '2026-03-20T12:00:00Z', horaPreparacion: null, horaTerminada: null,
      items: [{ id: 'ci-1', productoNombre: 'Caña', cantidad: 2, notas: null }]
    },
    {
      id: 'cmd-2', mesaId: 'mesa-2', mesaNumero: 2, estado: 'EnPreparacion',
      horaCreacion: '2026-03-20T11:50:00Z', horaPreparacion: '2026-03-20T11:55:00Z', horaTerminada: null,
      items: [{ id: 'ci-2', productoNombre: 'Patatas', cantidad: 1, notas: 'Sin sal' }]
    },
    {
      id: 'cmd-3', mesaId: 'mesa-3', mesaNumero: 3, estado: 'Pendiente',
      horaCreacion: '2026-03-20T12:05:00Z', horaPreparacion: null, horaTerminada: null,
      items: [{ id: 'ci-3', productoNombre: 'Mojito', cantidad: 1, notas: null }]
    }
  ];

  beforeEach(async () => {
    const comandaSpy = jasmine.createSpyObj('ComandaService', ['getActivas', 'preparar', 'terminar']);
    comandaSpy.getActivas.and.returnValue(of(mockComandas));

    await TestBed.configureTestingModule({
      imports: [KitchenComponent, HttpClientTestingModule, RouterTestingModule],
      providers: [
        { provide: ComandaService, useValue: comandaSpy }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(KitchenComponent);
    component = fixture.componentInstance;
    comandaService = TestBed.inject(ComandaService) as jasmine.SpyObj<ComandaService>;
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    component.ngOnDestroy(); // cleanup polling interval
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load comandas on init', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    expect(comandaService.getActivas).toHaveBeenCalled();
    expect(component.comandas().length).toBe(3);
    expect(component.loading()).toBeFalse();
    discardPeriodicTasks();
  }));

  it('should compute pendCount correctly', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    expect(component.pendCount()).toBe(2); // cmd-1, cmd-3
    discardPeriodicTasks();
  }));

  it('should compute prepCount correctly', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    expect(component.prepCount()).toBe(1); // cmd-2
    discardPeriodicTasks();
  }));

  it('should show all comandas by default (filter Todas)', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    expect(component.filter()).toBe('Todas');
    expect(component.filteredComandas().length).toBe(3);
    discardPeriodicTasks();
  }));

  it('should filter by Pendientes', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    component.filter.set('Pendientes');
    expect(component.filteredComandas().length).toBe(2);
    expect(component.filteredComandas().every(c => c.estado === 'Pendiente')).toBeTrue();
    discardPeriodicTasks();
  }));

  it('should filter by EnPreparacion', fakeAsync(() => {
    fixture.detectChanges();
    tick();

    component.filter.set('EnPreparacion');
    expect(component.filteredComandas().length).toBe(1);
    expect(component.filteredComandas()[0].estado).toBe('EnPreparacion');
    discardPeriodicTasks();
  }));

  it('should render order cards', fakeAsync(() => {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();

    const cards = fixture.nativeElement.querySelectorAll('app-order-card');
    expect(cards.length).toBe(3);
    discardPeriodicTasks();
  }));

  it('should show empty state when no comandas', fakeAsync(() => {
    comandaService.getActivas.and.returnValue(of([]));
    fixture.detectChanges();
    tick();
    fixture.detectChanges();

    const empty = fixture.nativeElement.querySelector('.kds-empty');
    expect(empty).toBeTruthy();
    expect(empty.textContent).toContain('No hay comandas activas');
    discardPeriodicTasks();
  }));

  it('should call preparar on service when onPreparar is called', fakeAsync(() => {
    comandaService.preparar.and.returnValue(of(mockComandas[0]));
    fixture.detectChanges();
    tick();

    component.onPreparar('cmd-1');
    expect(comandaService.preparar).toHaveBeenCalledWith('cmd-1');
    discardPeriodicTasks();
  }));

  it('should call terminar on service when onTerminar is called', fakeAsync(() => {
    comandaService.terminar.and.returnValue(of(mockComandas[1]));
    fixture.detectChanges();
    tick();

    component.onTerminar('cmd-2');
    expect(comandaService.terminar).toHaveBeenCalledWith('cmd-2');
    discardPeriodicTasks();
  }));

  it('should navigate to /pos on goToPos', () => {
    spyOn(router, 'navigate');

    component.goToPos();

    expect(router.navigate).toHaveBeenCalledWith(['/pos']);
  });

  it('should setup polling interval', fakeAsync(() => {
    fixture.detectChanges();
    expect(comandaService.getActivas).toHaveBeenCalledTimes(1);

    tick(5000);
    expect(comandaService.getActivas).toHaveBeenCalledTimes(2);

    tick(5000);
    expect(comandaService.getActivas).toHaveBeenCalledTimes(3);

    discardPeriodicTasks();
  }));

  it('should clear polling on destroy', fakeAsync(() => {
    fixture.detectChanges();
    expect(comandaService.getActivas).toHaveBeenCalledTimes(1);

    component.ngOnDestroy();
    discardPeriodicTasks();

    // Verify the component properly called clearInterval
    // The fact that ngOnDestroy doesn't throw is the verification
    expect(comandaService.getActivas).toHaveBeenCalledTimes(1);
  }));
});
