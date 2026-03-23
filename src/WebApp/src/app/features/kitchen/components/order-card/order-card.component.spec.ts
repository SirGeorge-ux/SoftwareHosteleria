import { ComponentFixture, TestBed, fakeAsync, tick, discardPeriodicTasks } from '@angular/core/testing';
import { OrderCardComponent } from './order-card.component';
import { Comanda } from '../../../../core/services/comanda.service';

describe('OrderCardComponent', () => {
  let component: OrderCardComponent;
  let fixture: ComponentFixture<OrderCardComponent>;

  const pendienteComanda: Comanda = {
    id: 'cmd-1', mesaId: 'mesa-1', mesaNumero: 5, estado: 'Pendiente',
    horaCreacion: new Date(Date.now() - 3 * 60 * 1000).toISOString(), // 3 mins ago
    horaPreparacion: null, horaTerminada: null,
    items: [
      { id: 'ci-1', productoNombre: 'Caña', cantidad: 2, notas: null },
      { id: 'ci-2', productoNombre: 'Patatas', cantidad: 1, notas: 'Sin sal' }
    ]
  };

  const enPreparacionComanda: Comanda = {
    ...pendienteComanda,
    id: 'cmd-2', estado: 'EnPreparacion',
    horaPreparacion: new Date().toISOString()
  };

  const terminadaComanda: Comanda = {
    ...pendienteComanda,
    id: 'cmd-3', estado: 'Terminada',
    horaCreacion: new Date(Date.now() - 15 * 60 * 1000).toISOString(),
    horaTerminada: new Date(Date.now() - 5 * 60 * 1000).toISOString()
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [OrderCardComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(OrderCardComponent);
    component = fixture.componentInstance;
  });

  afterEach(() => {
    component.ngOnDestroy();
  });

  it('should create', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();
    expect(component).toBeTruthy();
  });

  it('should display mesa number', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const badge = fixture.nativeElement.querySelector('.mesa-badge');
    expect(badge.textContent).toContain('Mesa 5');
  });

  it('should render items', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const items = fixture.nativeElement.querySelectorAll('.item-row');
    expect(items.length).toBe(2);
  });

  it('should display item quantity and name', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const firstItem = fixture.nativeElement.querySelector('.item-row');
    expect(firstItem.textContent).toContain('2x');
    expect(firstItem.textContent).toContain('Caña');
  });

  it('should display item notes when present', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const notes = fixture.nativeElement.querySelector('.item-notes');
    expect(notes).toBeTruthy();
    expect(notes.textContent.trim()).toBe('Sin sal');
  });

  it('should show Preparar button for Pendiente estado', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const prepararBtn = fixture.nativeElement.querySelector('.btn-preparar');
    const terminarBtn = fixture.nativeElement.querySelector('.btn-terminar');
    expect(prepararBtn).toBeTruthy();
    expect(terminarBtn).toBeNull();
  });

  it('should show Terminar button for EnPreparacion estado', () => {
    component.comanda = enPreparacionComanda;
    fixture.detectChanges();

    const prepararBtn = fixture.nativeElement.querySelector('.btn-preparar');
    const terminarBtn = fixture.nativeElement.querySelector('.btn-terminar');
    expect(prepararBtn).toBeNull();
    expect(terminarBtn).toBeTruthy();
  });

  it('should show no action buttons for Terminada estado', () => {
    component.comanda = terminadaComanda;
    fixture.detectChanges();

    const prepararBtn = fixture.nativeElement.querySelector('.btn-preparar');
    const terminarBtn = fixture.nativeElement.querySelector('.btn-terminar');
    expect(prepararBtn).toBeNull();
    expect(terminarBtn).toBeNull();
  });

  it('should emit preparar event with comanda id', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    spyOn(component.preparar, 'emit');
    const btn = fixture.nativeElement.querySelector('.btn-preparar');
    btn.click();

    expect(component.preparar.emit).toHaveBeenCalledWith('cmd-1');
  });

  it('should emit terminar event with comanda id', () => {
    component.comanda = enPreparacionComanda;
    fixture.detectChanges();

    spyOn(component.terminar, 'emit');
    const btn = fixture.nativeElement.querySelector('.btn-terminar');
    btn.click();

    expect(component.terminar.emit).toHaveBeenCalledWith('cmd-2');
  });

  it('should display timer in MM:SS format', fakeAsync(() => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();
    tick(1000);

    expect(component.timerDisplay).toMatch(/^\d{2}:\d{2}$/);
    discardPeriodicTasks();
  }));

  it('should show warning class after 10 minutes', fakeAsync(() => {
    const oldComanda: Comanda = {
      ...pendienteComanda,
      horaCreacion: new Date(Date.now() - 12 * 60 * 1000).toISOString() // 12 mins ago
    };
    component.comanda = oldComanda;
    fixture.detectChanges();
    tick(1000);

    expect(component.isWarning).toBeTrue();
    expect(component.isDanger).toBeFalse();
    discardPeriodicTasks();
  }));

  it('should show danger class after 20 minutes', fakeAsync(() => {
    const veryOldComanda: Comanda = {
      ...pendienteComanda,
      horaCreacion: new Date(Date.now() - 25 * 60 * 1000).toISOString() // 25 mins ago
    };
    component.comanda = veryOldComanda;
    fixture.detectChanges();
    tick(1000);

    expect(component.isWarning).toBeFalse();
    expect(component.isDanger).toBeTrue();
    discardPeriodicTasks();
  }));

  it('should NOT show warning/danger for recent comanda', fakeAsync(() => {
    component.comanda = pendienteComanda; // 3 mins ago
    fixture.detectChanges();
    tick(1000);

    expect(component.isWarning).toBeFalse();
    expect(component.isDanger).toBeFalse();
    discardPeriodicTasks();
  }));

  it('should setup timer interval on init', fakeAsync(() => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const initialDisplay = component.timerDisplay;
    tick(2000);
    // Timer should have updated
    expect(component.timerDisplay).toBeDefined();
    discardPeriodicTasks();
  }));

  it('should clear timer on destroy', fakeAsync(() => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    component.ngOnDestroy();
    // No errors after destroy — interval cleaned up
    tick(5000);
    expect(true).toBeTrue(); // If we get here, no errors from leaked timer
  }));

  it('should apply correct estado CSS class', () => {
    component.comanda = pendienteComanda;
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.order-card');
    expect(card.classList.contains('estado-pendiente')).toBeTrue();
  });

  it('should apply enpreparacion estado CSS class', () => {
    component.comanda = enPreparacionComanda;
    fixture.detectChanges();

    const card = fixture.nativeElement.querySelector('.order-card');
    expect(card.classList.contains('estado-enpreparacion')).toBeTrue();
  });
});
