import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { MarketplaceControls } from './marketplace-controls';
import { MarketplaceControl } from './marketplace-api';

const CONTROLS_URL = '/api/products/marketplace-controls';

describe('MarketplaceControls', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [MarketplaceControls],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the products with their marketplace flags', async () => {
    const fixture = TestBed.createComponent(MarketplaceControls);
    fixture.detectChanges(); // initial render fires the httpResource request

    const controls: MarketplaceControl[] = [
      {
        id: 1,
        sku: 'SKU-001',
        name: 'Mealie Meal 10kg',
        brand: 'Pearlenta',
        categoryName: 'Groceries',
        price: 9.5,
        unitOfMeasure: 'each',
        status: 'Active',
        isMarketplaceVisible: true,
        showPrice: true,
        showAvailability: false,
      },
    ];
    httpMock.expectOne(CONTROLS_URL).flush(controls);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Mealie Meal 10kg');
    expect(html).toContain('Published');
    expect(html).toContain('1 published');
  });

  it('shows an empty state when no products exist', async () => {
    const fixture = TestBed.createComponent(MarketplaceControls);
    fixture.detectChanges();

    httpMock.expectOne(CONTROLS_URL).flush([]);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('No products found');
  });
});
