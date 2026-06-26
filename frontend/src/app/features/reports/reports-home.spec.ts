import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ReportsHome } from './reports-home';

describe('ReportsHome', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [ReportsHome],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders a card linking to each report', async () => {
    const fixture = TestBed.createComponent(ReportsHome);
    fixture.detectChanges();
    await fixture.whenStable();

    const el = fixture.nativeElement as HTMLElement;
    const html = el.textContent ?? '';
    expect(html).toContain('Sales');
    expect(html).toContain('Sales by payment method');
    expect(html).toContain('Inventory on hand');
    expect(html).toContain('Low stock');
    expect(html).toContain('Top selling');

    const hrefs = Array.from(el.querySelectorAll('a')).map((a) => a.getAttribute('href'));
    expect(hrefs).toContain('/reports/sales');
    expect(hrefs).toContain('/reports/inventory-on-hand');
    expect(hrefs).toContain('/reports/top-selling');
  });
});
