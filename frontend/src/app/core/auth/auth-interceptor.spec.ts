import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SessionResponse } from './auth-api';
import { authInterceptor } from './auth-interceptor';

const session: SessionResponse = {
  accessToken: 'access-1',
  accessTokenExpiresAtUtc: '2026-06-13T12:00:00Z',
  refreshToken: 'refresh-1',
  userId: 7,
  email: 'owner@shop.example',
  username: 'owner',
  role: 'Owner',
};

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    localStorage.setItem('siz.session', JSON.stringify(session));
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('attaches the bearer token to outgoing requests', async () => {
    const request = firstValueFrom(http.get('/api/users'));
    const req = httpMock.expectOne('/api/users');
    expect(req.request.headers.get('Authorization')).toBe('Bearer access-1');
    req.flush([]);
    await request;
  });

  it('on 401 refreshes once and retries the request with the new token', async () => {
    const request = firstValueFrom(http.get('/api/users'));

    httpMock
      .expectOne('/api/users')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    const refreshReq = httpMock.expectOne('/api/auth/refresh');
    expect(refreshReq.request.body).toEqual({ refreshToken: 'refresh-1' });
    refreshReq.flush({ ...session, accessToken: 'access-2', refreshToken: 'refresh-2' });

    // Allow the refresh promise to settle before the retry is issued.
    await new Promise((resolve) => setTimeout(resolve));

    const retried = httpMock.expectOne('/api/users');
    expect(retried.request.headers.get('Authorization')).toBe('Bearer access-2');
    retried.flush([{ id: 1 }]);

    await expect(request).resolves.toEqual([{ id: 1 }]);
  });

  it('redirects to /sign-in with returnUrl when the refresh also fails', async () => {
    const navigateSpy = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const request = firstValueFrom(http.get('/api/users'));

    httpMock
      .expectOne('/api/users')
      .flush(null, { status: 401, statusText: 'Unauthorized' });
    httpMock
      .expectOne('/api/auth/refresh')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(request).rejects.toBeTruthy();
    expect(navigateSpy).toHaveBeenCalledWith(['/sign-in'], {
      queryParams: { returnUrl: router.url },
    });
    expect(localStorage.getItem('siz.session')).toBeNull();
  });

  it('does not attempt a refresh for failed sign-in requests', async () => {
    const request = firstValueFrom(http.post('/api/auth/sign-in', {}));
    httpMock
      .expectOne('/api/auth/sign-in')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(request).rejects.toBeTruthy();
    httpMock.expectNone('/api/auth/refresh');
  });
});
