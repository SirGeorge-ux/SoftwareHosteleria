import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ProductGridComponent } from './product-grid.component';
import { CategoriaConProductos, Producto } from '../../../../core/models/producto.model';

describe('ProductGridComponent', () => {
  let component: ProductGridComponent;
  let fixture: ComponentFixture<ProductGridComponent>;

  const mockCatalogo: CategoriaConProductos[] = [
    {
      id: 'cat-1', nombre: 'Cervezas', colorHex: '#FFA500', orden: 1,
      productos: [
        { id: 'p-1', nombre: 'Caña', precio: 1.50, franjaDisponible: null, orden: 1, activo: true, codigoCorto: 'CA', categoriaId: 'cat-1', categoriaNombre: 'Cervezas' },
        { id: 'p-2', nombre: 'Jarra', precio: 4.00, franjaDisponible: null, orden: 2, activo: true, codigoCorto: 'JA', categoriaId: 'cat-1', categoriaNombre: 'Cervezas' }
      ]
    },
    {
      id: 'cat-2', nombre: 'Refrescos', colorHex: '#00BFFF', orden: 2,
      productos: [
        { id: 'p-3', nombre: 'Coca-Cola', precio: 2.00, franjaDisponible: null, orden: 1, activo: true, codigoCorto: 'CC', categoriaId: 'cat-2', categoriaNombre: 'Refrescos' }
      ]
    }
  ];

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ProductGridComponent]
    }).compileComponents();

    fixture = TestBed.createComponent(ProductGridComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should render loading skeletons when loading is true', () => {
    component.loading = true;
    fixture.detectChanges();

    const skeletons = fixture.nativeElement.querySelectorAll('.skeleton-section');
    expect(skeletons.length).toBe(4);
  });

  it('should NOT render skeletons when loading is false', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    const skeletons = fixture.nativeElement.querySelectorAll('.skeleton-section');
    expect(skeletons.length).toBe(0);
  });

  it('should render category sections', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    const sections = fixture.nativeElement.querySelectorAll('.category-section');
    expect(sections.length).toBe(2);
  });

  it('should render category names', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    const names = fixture.nativeElement.querySelectorAll('.category-name');
    expect(names[0].textContent.trim()).toBe('Cervezas');
    expect(names[1].textContent.trim()).toBe('Refrescos');
  });

  it('should render product buttons', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    const productBtns = fixture.nativeElement.querySelectorAll('.product-btn:not(.more-btn)');
    expect(productBtns.length).toBe(3);
  });

  it('should emit productoClick when a product is clicked', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    spyOn(component.productoClick, 'emit');
    const firstProductBtn = fixture.nativeElement.querySelector('.product-btn');
    firstProductBtn.click();

    expect(component.productoClick.emit).toHaveBeenCalledWith(mockCatalogo[0].productos[0]);
  });

  it('should show "Más artículos" button when category has more than 8 products', () => {
    const bigCategory: CategoriaConProductos = {
      id: 'cat-big', nombre: 'Muchos', colorHex: '#FF0000', orden: 1,
      productos: Array.from({ length: 10 }, (_, i) => ({
        id: `p-${i}`, nombre: `Prod ${i}`, precio: 1.00, franjaDisponible: null,
        orden: i, activo: true, codigoCorto: null, categoriaId: 'cat-big', categoriaNombre: 'Muchos'
      }))
    };

    component.loading = false;
    component.catalogo = [bigCategory];
    fixture.detectChanges();

    const moreBtn = fixture.nativeElement.querySelector('.more-btn');
    expect(moreBtn).toBeTruthy();
  });

  it('should NOT show "Más artículos" button when category has 8 or fewer products', () => {
    component.loading = false;
    component.catalogo = mockCatalogo;
    fixture.detectChanges();

    const moreBtn = fixture.nativeElement.querySelector('.more-btn');
    expect(moreBtn).toBeNull();
  });
});
