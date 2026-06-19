import { ComponentFixture, TestBed } from '@angular/core/testing';
import { TicketPanelComponent } from './ticket-panel.component';
import { MesaDetalle } from '../../../../core/models/mesa.model';

describe('TicketPanelComponent', () => {
  let component: TicketPanelComponent;
  let fixture: ComponentFixture<TicketPanelComponent>;

  const mockMesaDetalle: MesaDetalle = {
    id: 'mesa-1', numero: 5, nombre: 'Terraza 5', estado: 'Ocupada',
    comensales: 3, horaApertura: '2026-03-20T12:00:00Z', nombreEmpleado: 'Carlos',
    isSystemDiagnostic: false, total: 18.50,
    items: [
      { id: 'i-1', productoId: 'p-1', nombreProducto: 'Caña', cantidad: 2, precioUnitario: 1.50, subtotal: 3.00, enviadoACocina: false, esInvitacion: false, notas: null, horaPedido: '2026-03-20T12:05:00Z' },
      { id: 'i-2', productoId: 'p-2', nombreProducto: 'Patatas Bravas', cantidad: 1, precioUnitario: 5.50, subtotal: 5.50, enviadoACocina: true, esInvitacion: false, notas: 'Extra picante', horaPedido: '2026-03-20T12:06:00Z' },
      { id: 'i-3', productoId: 'p-3', nombreProducto: 'Mojito', cantidad: 1, precioUnitario: 10.00, subtotal: 10.00, enviadoACocina: false, esInvitacion: true, notas: null, horaPedido: '2026-03-20T12:10:00Z' }
    ]
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TicketPanelComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(TicketPanelComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should show empty state when no mesa is set', () => {
    component.mesa = null;
    fixture.detectChanges();

    const emptyState = fixture.nativeElement.querySelector('.ticket-empty-state');
    expect(emptyState).toBeTruthy();
    expect(emptyState.textContent).toContain('Ninguna mesa seleccionada');
  });

  it('should show mesa info when mesa is set', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const mesaNum = fixture.nativeElement.querySelector('.ticket-mesa-num');
    expect(mesaNum.textContent).toContain('Mesa 5');
  });

  it('should show employee name', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const empleado = fixture.nativeElement.querySelector('.ticket-empleado');
    expect(empleado.textContent.trim()).toBe('Carlos');
  });

  it('should show "Sin camarero" when no employee', () => {
    component.mesa = { ...mockMesaDetalle, nombreEmpleado: null };
    fixture.detectChanges();

    const empleado = fixture.nativeElement.querySelector('.ticket-empleado');
    expect(empleado.textContent.trim()).toBe('Sin camarero');
  });

  it('should render all items', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const rows = fixture.nativeElement.querySelectorAll('.ticket-row');
    expect(rows.length).toBe(3);
  });

  it('should display product names', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const firstRow = fixture.nativeElement.querySelector('.ticket-row .col-article');
    expect(firstRow.textContent).toContain('Caña');
  });

  it('should display item notes when present', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const notes = fixture.nativeElement.querySelector('.item-notes');
    expect(notes).toBeTruthy();
    expect(notes.textContent.trim()).toBe('Extra picante');
  });

  it('should mark invitacion items', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();

    const invitacionRows = fixture.nativeElement.querySelectorAll('.ticket-row.invitacion');
    expect(invitacionRows.length).toBe(1);
  });

  it('should show empty products message when mesa has no items', () => {
    component.mesa = { ...mockMesaDetalle, items: [] };
    fixture.detectChanges();

    const emptyMsg = fixture.nativeElement.querySelector('.ticket-empty');
    expect(emptyMsg).toBeTruthy();
    expect(emptyMsg.textContent).toContain('Sin productos');
  });

  it('should display diagnostic indicator when isSystemDiagnostic is true', () => {
    component.mesa = { ...mockMesaDetalle, isSystemDiagnostic: true };
    fixture.detectChanges();
 
    const diagIndicator = fixture.nativeElement.querySelector('.diag-indicator');
    expect(diagIndicator).toBeTruthy();
  });
 
  it('should NOT display diagnostic indicator when isSystemDiagnostic is false', () => {
    component.mesa = mockMesaDetalle;
    fixture.detectChanges();
 
    const diagIndicator = fixture.nativeElement.querySelector('.diag-indicator');
    expect(diagIndicator).toBeNull();
  });

  it('should show loading spinner when loading', () => {
    component.mesa = mockMesaDetalle;
    component.loading = true;
    fixture.detectChanges();

    const spinner = fixture.nativeElement.querySelector('.ticket-loading');
    expect(spinner).toBeTruthy();
  });
});
