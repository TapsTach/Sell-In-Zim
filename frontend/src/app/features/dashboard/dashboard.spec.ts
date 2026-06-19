import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Dashboard } from './dashboard';
import { ProductSummary } from '../products/products-api';

const SESSION = JSON.stringify({
  accessToken: 'a',
  refreshToken: 'r',
  userId: 1,
  role: 'Owner',
  username: 'Ada',
  email: 'owner@shop.example',
});

const PRODUCTS: ProductSummary[] = [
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
  {
    id: 2,
    sku: 'SKU-002',
    name: 'Cooking Oil 2L',
    brand: null,
    price: 4.25,
    unitOfMeasure: 'each',
    status: 'Inactive',
    isMarketplaceVisible: false,
    categoryName: null,
  },
];

describe('Dashboard', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    localStorage.setItem('siz.session', SESSION);
    await TestBed.configureTestingModule({
      imports: [Dashboard],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders headline counts from the products resource', async () => {
    const fixture = TestBed.createComponent(Dashboard);
    fixture.detectChanges();

    httpMock.expectOne('/api/products').flush(PRODUCTS);
    await fixture.whenStable();
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Welcome, Ada');
    expect(text).toContain('Products');
    expect(text).toContain('Marketplace-visible');
    expect(text).toContain('Active');
  });

  it('shows an empty state when the catalogue is empty', async () => {
    const fixture = TestBed.createComponent(Dashboard);
    fixture.detectChanges();

    httpMock.expectOne('/api/products').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No products yet');
  });
});
