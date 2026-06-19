import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SessionResponse } from '../auth/auth-api';
import { BusinessApi } from '../business/business-api';
import { Shell } from './shell';

function seedSession(role: SessionResponse['role']): void {
  const session: SessionResponse = {
    accessToken: 'a',
    accessTokenExpiresAtUtc: '2999-01-01T00:00:00Z',
    refreshToken: 'r',
    userId: 1,
    email: 'user@example.com',
    username: 'Ada Lovelace',
    role,
  };
  localStorage.setItem('siz.session', JSON.stringify(session));
}

describe('Shell', () => {
  let httpMock: HttpTestingController;

  async function render() {
    await TestBed.configureTestingModule({
      imports: [Shell],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(Shell);
    fixture.detectChanges();
    // BusinessApi.profile fires on first render; resolve it so whenStable settles.
    httpMock.expectOne('/api/business/profile').flush(null);
    await fixture.whenStable();
    return fixture;
  }

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('renders the back-office nav for an owner with Dashboard, Products, and admin entries', async () => {
    seedSession('Owner');
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    // Role-exclusive landing renders as a top-level link.
    expect(el.querySelector('a[href="/dashboard"]')).not.toBeNull();
    // Products is a single top-level link.
    expect(el.querySelector('a[href="/products"]')).not.toBeNull();
    // Admin area at the bottom.
    expect(el.querySelector('.sidebar-admin a[href="/business"]')).not.toBeNull();
    expect(el.querySelector('.sidebar-admin a[href="/users"]')).not.toBeNull();
  });

  it('falls back to the brand name when the business profile is not configured', async () => {
    seedSession('Owner');
    const fixture = await render();
    const api = TestBed.inject(BusinessApi);
    expect(api.profile.value()).toBeNull();
    expect(api.profile.error()).toBeUndefined();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Sale In Zim');
  });

  it('treats a 404 profile (business not configured) as null without throwing', async () => {
    seedSession('Administrator');
    await TestBed.configureTestingModule({
      imports: [Shell],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(Shell);
    fixture.detectChanges();
    httpMock
      .expectOne('/api/business/profile')
      .flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();

    const api = TestBed.inject(BusinessApi);
    expect(api.profile.value()).toBeNull();
    expect(api.profile.error()).toBeUndefined();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Sale In Zim');
  });

  it('shows the business name from the loaded profile', async () => {
    seedSession('Owner');
    await TestBed.configureTestingModule({
      imports: [Shell],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    httpMock = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(Shell);
    fixture.detectChanges();
    httpMock.expectOne('/api/business/profile').flush({
      name: 'Harare Hardware',
      category: 'Retail',
      address: null,
      contactEmail: null,
      contactPhone: null,
      logoBlobReference: null,
    });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Harare Hardware');
  });

  it('hides admin entries for a stock clerk and shows no dashboard link', async () => {
    seedSession('StockClerk');
    const fixture = await render();
    const el = fixture.nativeElement as HTMLElement;

    // StockClerk reaches Products but not the dashboard or admin area.
    expect(el.querySelector('a[href="/products"]')).not.toBeNull();
    expect(el.querySelector('a[href="/dashboard"]')).toBeNull();
    expect(el.querySelector('.sidebar-admin')).toBeNull();
  });
});
