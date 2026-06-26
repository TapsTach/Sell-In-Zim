import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SalesReport as SalesReportComponent } from './sales-report';
import { SalesReport } from './reports-api';

/**
 * The other reports' httpResources are eager and fire from the shared root ReportsStore. Drain
 * them by bare path (match ignores the query string) so the test can settle and verify cleanly.
 */
function drainOtherReports(httpMock: HttpTestingController): void {
  httpMock.match('/api/reports/sales-by-payment-method').forEach((r) =>
    r.flush({ rows: [], totalAmount: 0 }),
  );
  httpMock.match('/api/reports/inventory-on-hand').forEach((r) =>
    r.flush({ rows: [], totalValuation: 0 }),
  );
  httpMock.match('/api/reports/low-stock').forEach((r) => r.flush([]));
  httpMock
    .match((req) => req.url.startsWith('/api/reports/top-selling'))
    .forEach((r) => r.flush([]));
}

describe('SalesReport', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [SalesReportComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the sales report buckets and totals returned by the API', async () => {
    const fixture = TestBed.createComponent(SalesReportComponent);
    fixture.detectChanges(); // initial render fires the httpResource request

    const report: SalesReport = {
      buckets: [
        { period: '2026-06-01', count: 4, gross: 120, discount: 10, tax: 15, net: 125 },
      ],
      totalCount: 4,
      totalGross: 120,
      totalDiscount: 10,
      totalTax: 15,
      totalNet: 125,
    };
    httpMock.expectOne('/api/reports/sales?period=Daily').flush(report);
    // ReportsStore is providedIn root: its other report httpResources are eager and fire when the
    // store is constructed in this injector. Drain them so whenStable() / verify() don't hang.
    drainOtherReports(httpMock);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('2026-06-01');
    expect(html).toContain('$120.00');
    expect(html).toContain('$125.00');
  });

  it('shows an empty state when there are no sales in range', async () => {
    const fixture = TestBed.createComponent(SalesReportComponent);
    fixture.detectChanges();

    httpMock.expectOne('/api/reports/sales?period=Daily').flush({
      buckets: [],
      totalCount: 0,
      totalGross: 0,
      totalDiscount: 0,
      totalTax: 0,
      totalNet: 0,
    });
    drainOtherReports(httpMock);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('No sales in this range');
  });
});
