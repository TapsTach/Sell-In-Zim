import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProductSummary } from '../products/products-api';
import { Pos } from './pos';

describe('Pos', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [Pos],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the POS screen with an empty cart', async () => {
    const fixture = TestBed.createComponent(Pos);
    fixture.detectChanges();

    // The shared SalesStore eagerly loads the sales list; drain it so verify() is clean.
    httpMock.match('/api/sales').forEach((req) => req.flush([]));
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Point of Sale');
    expect(html).toContain('Cart is empty');
  });

  it('shows product search results when the API responds', async () => {
    const fixture = TestBed.createComponent(Pos);
    const component = fixture.componentInstance as unknown as { store: { productSearch: { set(v: string): void } } };
    fixture.detectChanges();
    httpMock.match('/api/sales').forEach((req) => req.flush([]));

    // Drive the product-search httpResource by setting the search term.
    component.store.productSearch.set('mealie');
    fixture.detectChanges();

    const products: ProductSummary[] = [
      {
        id: 1,
        sku: 'SKU-001',
        name: 'Mealie Meal 10kg',
        brand: 'Pearlenta',
        price: 9.5,
        unitOfMeasure: 'each',
        status: 'Active',
        isMarketplaceVisible: true,
        categoryName: 'Groceries',
      },
    ];
    httpMock.expectOne('/api/products?search=mealie').flush(products);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Mealie Meal 10kg');
    expect(html).toContain('SKU-001');
  });
});
