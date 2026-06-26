import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CustomerList } from './customer-list';
import { CustomerSummary } from './customers-api';

describe('CustomerList', () => {
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [CustomerList],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the customers returned by the API', async () => {
    const fixture = TestBed.createComponent(CustomerList);
    fixture.detectChanges(); // initial render fires the httpResource request

    const customers: CustomerSummary[] = [
      {
        id: 1,
        fullName: 'Tendai Moyo',
        phone: '+263771234567',
        email: 'tendai@example.com',
        isCreditCustomer: true,
      },
    ];
    httpMock.expectOne('/api/customers').flush(customers);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('Tendai Moyo');
    expect(html).toContain('+263771234567');
    expect(html).toContain('Credit');
  });

  it('shows an empty state when no customers exist', async () => {
    const fixture = TestBed.createComponent(CustomerList);
    fixture.detectChanges();

    httpMock.expectOne('/api/customers').flush([]);
    await fixture.whenStable();

    const html = (fixture.nativeElement as HTMLElement).textContent;
    expect(html).toContain('No customers found');
  });
});
