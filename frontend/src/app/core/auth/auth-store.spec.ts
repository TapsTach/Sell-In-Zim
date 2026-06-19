import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SessionResponse } from './auth-api';
import { AuthStore, landingPathFor } from './auth-store';

const session: SessionResponse = {
  accessToken: 'access-1',
  accessTokenExpiresAtUtc: '2026-06-13T12:00:00Z',
  refreshToken: 'refresh-1',
  userId: 7,
  email: 'owner@shop.example',
  username: 'owner',
  role: 'Owner',
};

describe('AuthStore', () => {
  let store: AuthStore;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(AuthStore);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('starts unauthenticated when nothing is persisted', () => {
    expect(store.isAuthenticated()).toBe(false);
    expect(store.role()).toBeNull();
  });

  it('signs in, exposes the session, and persists it to localStorage', async () => {
    const signIn = store.signIn('owner@shop.example', 'pw');
    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await signIn;

    expect(store.isAuthenticated()).toBe(true);
    expect(store.role()).toBe('Owner');
    expect(store.accessToken()).toBe('access-1');
    expect(JSON.parse(localStorage.getItem('siz.session')!).refreshToken).toBe('refresh-1');
  });

  it('throws on invalid credentials and stays signed out', async () => {
    const signIn = store.signIn('owner@shop.example', 'wrong');
    httpMock
      .expectOne('/api/auth/sign-in')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(signIn).rejects.toBeTruthy();
    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('siz.session')).toBeNull();
  });

  it('signs out via the API and clears the persisted session', async () => {
    const signIn = store.signIn('owner@shop.example', 'pw');
    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await signIn;

    const signOut = store.signOut();
    const req = httpMock.expectOne('/api/auth/sign-out');
    expect(req.request.body).toEqual({ refreshToken: 'refresh-1' });
    req.flush(null);
    await signOut;

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('siz.session')).toBeNull();
  });

  it('refreshes the session and rotates tokens', async () => {
    const signIn = store.signIn('owner@shop.example', 'pw');
    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await signIn;

    const refresh = store.refreshSession();
    const req = httpMock.expectOne('/api/auth/refresh');
    expect(req.request.body).toEqual({ refreshToken: 'refresh-1' });
    req.flush({ ...session, accessToken: 'access-2', refreshToken: 'refresh-2' });

    await expect(refresh).resolves.toBe(true);
    expect(store.accessToken()).toBe('access-2');
  });

  it('shares a single in-flight refresh between concurrent callers', async () => {
    const signIn = store.signIn('owner@shop.example', 'pw');
    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await signIn;

    const first = store.refreshSession();
    const second = store.refreshSession();
    httpMock.expectOne('/api/auth/refresh').flush({ ...session, accessToken: 'access-2' });

    await expect(Promise.all([first, second])).resolves.toEqual([true, true]);
  });

  it('clears the session when the refresh token is rejected', async () => {
    const signIn = store.signIn('owner@shop.example', 'pw');
    httpMock.expectOne('/api/auth/sign-in').flush(session);
    await signIn;

    const refresh = store.refreshSession();
    httpMock
      .expectOne('/api/auth/refresh')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(refresh).resolves.toBe(false);
    expect(store.isAuthenticated()).toBe(false);
  });

  it('maps roles to their landing paths', () => {
    expect(landingPathFor('Owner')).toBe('/dashboard');
    expect(landingPathFor('Administrator')).toBe('/dashboard');
    expect(landingPathFor('Manager')).toBe('/dashboard');
    expect(landingPathFor('Cashier')).toBe('/products');
    expect(landingPathFor('StockClerk')).toBe('/products');
  });
});
