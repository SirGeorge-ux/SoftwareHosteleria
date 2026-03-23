import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { PosHeaderComponent } from './pos-header.component';
import { MesaService } from '../../../../core/services/mesa.service';
import { Mesa } from '../../../../core/models/mesa.model';
import { of } from 'rxjs';

describe('PosHeaderComponent', () => {
  let component: PosHeaderComponent;
  let fixture: ComponentFixture<PosHeaderComponent>;
  let mesaService: jasmine.SpyObj<MesaService>;

  const mesaLibre: Mesa = {
    id: 'mesa-1', numero: 1, nombre: 'Terraza 1', estado: 'Libre',
    comensales: 0, horaApertura: null, nombreEmpleado: null,
    totalActual: 0, totalItems: 0, isGhostMode: false
  };

  const mesaOcupada: Mesa = {
    id: 'mesa-2', numero: 2, nombre: 'Interior 1', estado: 'Ocupada',
    comensales: 4, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Ana',
    totalActual: 25.00, totalItems: 5, isGhostMode: false
  };

  beforeEach(async () => {
    const mesaServiceSpy = jasmine.createSpyObj('MesaService', ['abrir']);

    await TestBed.configureTestingModule({
      imports: [PosHeaderComponent, HttpClientTestingModule],
      providers: [
        { provide: MesaService, useValue: mesaServiceSpy }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(PosHeaderComponent);
    component = fixture.componentInstance;
    mesaService = TestBed.inject(MesaService) as jasmine.SpyObj<MesaService>;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display "Seleccionar Mesa" when no mesa is active', () => {
    component.mesaActiva = null;
    fixture.detectChanges();

    const label = fixture.nativeElement.querySelector('.mesa-label');
    expect(label.textContent.trim()).toBe('Seleccionar Mesa');
  });

  it('should display mesa number when a mesa is active', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    const label = fixture.nativeElement.querySelector('.mesa-label');
    expect(label.textContent.trim()).toBe('Mesa 2');
  });

  it('should display mesa estado badge', () => {
    component.mesaActiva = mesaOcupada;
    fixture.detectChanges();

    const estado = fixture.nativeElement.querySelector('.mesa-estado');
    expect(estado.textContent.trim()).toBe('Ocupada');
  });

  it('should toggle dropdown on button click', () => {
    component.mesas = [mesaLibre, mesaOcupada];
    fixture.detectChanges();

    expect(component.showMesaDropdown).toBeFalse();

    const mesaBtn = fixture.nativeElement.querySelector('.mesa-btn');
    mesaBtn.click();

    expect(component.showMesaDropdown).toBeTrue();
  });

  it('should show mesa grid in dropdown when open', () => {
    component.mesas = [mesaLibre, mesaOcupada];
    component.showMesaDropdown = true;
    fixture.detectChanges();

    const cells = fixture.nativeElement.querySelectorAll('.mesa-cell');
    expect(cells.length).toBe(2);
  });

  it('should emit mesaSeleccionada when clicking an occupied mesa', () => {
    component.mesas = [mesaLibre, mesaOcupada];
    component.showMesaDropdown = true;
    fixture.detectChanges();

    spyOn(component.mesaSeleccionada, 'emit');
    const cells = fixture.nativeElement.querySelectorAll('.mesa-cell');
    // Second cell is the occupied mesa
    cells[1].click();

    expect(component.mesaSeleccionada.emit).toHaveBeenCalledWith(mesaOcupada);
    expect(component.showMesaDropdown).toBeFalse();
  });

  it('should call mesaService.abrir and emit mesaAbierta when clicking a free mesa', () => {
    const openedMesa: Mesa = { ...mesaLibre, estado: 'Ocupada', comensales: 2 };
    mesaService.abrir.and.returnValue(of(openedMesa));

    component.mesas = [mesaLibre, mesaOcupada];
    component.showMesaDropdown = true;
    fixture.detectChanges();

    spyOn(component.mesaAbierta, 'emit');
    const cells = fixture.nativeElement.querySelectorAll('.mesa-cell');
    cells[0].click();

    expect(mesaService.abrir).toHaveBeenCalledWith({ numero: 1, comensales: 2 });
    expect(component.mesaAbierta.emit).toHaveBeenCalledWith(openedMesa);
    expect(component.showMesaDropdown).toBeFalse();
  });

  it('should close dropdown when backdrop is clicked', () => {
    component.showMesaDropdown = true;
    fixture.detectChanges();

    const backdrop = fixture.nativeElement.querySelector('.backdrop');
    backdrop.click();

    expect(component.showMesaDropdown).toBeFalse();
  });
});
