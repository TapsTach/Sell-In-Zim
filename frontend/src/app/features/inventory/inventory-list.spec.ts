import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { InventoryList } from './inventory-list';
import { InventoryOverviewRow } from './inventory-api';

describe('InventoryList', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [InventoryList],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the inventory rows returned by the API', async () => {
    const fixture = TestBed.createComponent(InventoryList);
    fixture.detectChanges(); // initial render fires the httpResource request

    const rows: InventoryOverviewRow[] = [
      {
        productId: 1,
        sku: 'SKU-001',
        name: 'Mealie Meal 10kg',
        onHand: 5,
        reorderThreshold: 10,
        isLowStock: true,
      },
    ];
    httpMock.expectOne('/api/inventory').flush(rows);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Mealie Meal 10kg');
    expect(html).toContain('SKU-001');
    expect(html).toContain('Low stock');
  });

  it('shows an empty state when no products exist', async () => {
    const fixture = TestBed.createComponent(InventoryList);
    fixture.detectChanges();

    httpMock.expectOne('/api/inventory').flush([]);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('No products found');
  });
});
