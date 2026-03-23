import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActionSidebarComponent } from './action-sidebar.component';
import { Mesa } from '../../../../core/models/mesa.model';

describe('ActionSidebarComponent', () => {
  let component: ActionSidebarComponent;
  let fixture: ComponentFixture<ActionSidebarComponent>;

  const mesaOcupada: Mesa = {
    id: 'mesa-1', numero: 1, nombre: 'Mesa 1', estado: 'Ocupada',
    comensales: 4, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Juan',
    totalActual: 20.00, totalItems: 3, isGhostMode: false
  };

  const mesaCerrada: Mesa = { ...mesaOcupada, estado: 'Cerrada' };
  const mesaPendienteCobro: Mesa = { ...mesaOcupada, estado: 'PendienteCobro' };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ActionSidebarComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(ActionSidebarComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should disable cobrar button when no mesa is active', () => {
    component.mesaActiva = null;
    fixture.detectChanges();

    const cobrarBtn = fixture.nativeElement.querySelector('.cobrar-btn');
    expect(cobrarBtn.disabled).toBeTrue();
  });

  it('should enable cobrar button when mesa is Ocupada', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    const cobrarBtn = fixture.nativeElement.querySelector('.cobrar-btn');
    expect(cobrarBtn.disabled).toBeFalse();
  });

  it('should disable cobrar button when mesa is not Ocupada', () => {
    component.mesaActiva = mesaCerrada;
    fixture.detectChanges();

    const cobrarBtn = fixture.nativeElement.querySelector('.cobrar-btn');
    expect(cobrarBtn.disabled).toBeTrue();
  });

  it('should emit cobrar event on cobrar button click', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    spyOn(component.cobrar, 'emit');
    const cobrarBtn = fixture.nativeElement.querySelector('.cobrar-btn');
    cobrarBtn.click();

    expect(component.cobrar.emit).toHaveBeenCalled();
  });

  it('should show cerrar button only when mesa is Ocupada', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    const cerrarBtn = fixture.nativeElement.querySelector('.danger');
    expect(cerrarBtn).toBeTruthy();
    expect(cerrarBtn.textContent).toContain('Cerrar');
  });

  it('should NOT show cerrar button when mesa is Cerrada', () => {
    component.mesaActiva = mesaCerrada;
    fixture.detectChanges();

    const cerrarBtn = fixture.nativeElement.querySelector('.danger');
    expect(cerrarBtn).toBeNull();
  });

  it('should emit cerrar event on cerrar button click', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    spyOn(component.cerrar, 'emit');
    const cerrarBtn = fixture.nativeElement.querySelector('.danger');
    cerrarBtn.click();

    expect(component.cerrar.emit).toHaveBeenCalled();
  });

  it('should show liberar button when mesa is Cerrada', () => {
    component.mesaActiva = mesaCerrada;
    fixture.detectChanges();

    const liberarBtn = fixture.nativeElement.querySelector('.warning');
    expect(liberarBtn).toBeTruthy();
    expect(liberarBtn.textContent).toContain('Liberar');
  });

  it('should show liberar button when mesa is PendienteCobro', () => {
    component.mesaActiva = mesaPendienteCobro;
    fixture.detectChanges();

    const liberarBtn = fixture.nativeElement.querySelector('.warning');
    expect(liberarBtn).toBeTruthy();
  });

  it('should NOT show liberar button when mesa is Ocupada', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    const liberarBtn = fixture.nativeElement.querySelector('.warning');
    expect(liberarBtn).toBeNull();
  });

  it('should emit liberar event on liberar button click', () => {
    component.mesaActiva = mesaCerrada;
    fixture.detectChanges();

    spyOn(component.liberar, 'emit');
    const liberarBtn = fixture.nativeElement.querySelector('.warning');
    liberarBtn.click();

    expect(component.liberar.emit).toHaveBeenCalled();
  });

  it('should emit enviar event on apuntar button click', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    spyOn(component.enviar, 'emit');
    // Find the Apuntar button (second secondary button that's not disabled)
    const buttons = fixture.nativeElement.querySelectorAll('.action-btn.secondary');
    const apuntarBtn = Array.from(buttons).find((b: any) => b.textContent.includes('Apuntar')) as HTMLButtonElement;
    apuntarBtn.click();

    expect(component.enviar.emit).toHaveBeenCalled();
  });

  it('should disable secondary buttons when no mesa is active', () => {
    component.mesaActiva = null;
    fixture.detectChanges();

    const secondaryBtns = fixture.nativeElement.querySelectorAll('.action-btn.secondary');
    secondaryBtns.forEach((btn: HTMLButtonElement) => {
      expect(btn.disabled).toBeTrue();
    });
  });
});
