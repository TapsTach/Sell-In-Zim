import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ProductList } from './product-list';
import { ProductSummary } from './products-api';

describe('ProductList', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [ProductList],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the products returned by the API', async () => {
    const fixture = TestBed.createComponent(ProductList);
    fixture.detectChanges(); // initial render fires the httpResource request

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
    httpMock.expectOne('/api/products').flush(products);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Mealie Meal 10kg');
    expect(html).toContain('SKU-001');
    expect(html).toContain('Visible');
  });

  it('shows an empty state when no products exist', async () => {
    const fixture = TestBed.createComponent(ProductList);
    fixture.detectChanges();

    httpMock.expectOne('/api/products').flush([]);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('No products found');
  });
});
