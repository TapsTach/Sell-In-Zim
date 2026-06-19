import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { SessionResponse } from './auth-api';
import { authGuard, landingGuard, roleGuard } from './guards';

const session: SessionResponse = {
  accessToken: 'access-1',
  accessTokenExpiresAtUtc: '2026-06-13T12:00:00Z',
  refreshToken: 'refresh-1',
  userId: 7,
  email: 'manager@shop.example',
  username: 'manager',
  role: 'Manager',
};

function runGuard(guard: ReturnType<typeof roleGuard>, url = '/somewhere') {
  return TestBed.runInInjectionContext(() =>
    guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
  );
}

describe('route guards', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  afterEach(() => localStorage.clear());

  function setup(authenticated: boolean) {
    if (authenticated) {
      localStorage.setItem('siz.session', JSON.stringify(session));
    }
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
  }

  describe('authGuard', () => {
    it('redirects unauthenticated users to /sign-in preserving returnUrl', () => {
      setup(false);
      const result = runGuard(authGuard, '/users') as UrlTree;
      expect(result).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(result)).toBe('/sign-in?returnUrl=%2Fusers');
    });

    it('allows authenticated users through', () => {
      setup(true);
      expect(runGuard(authGuard)).toBe(true);
    });
  });

  describe('roleGuard', () => {
    it('allows users whose role is permitted', () => {
      setup(true);
      expect(runGuard(roleGuard('Manager', 'Owner'))).toBe(true);
    });

    it('redirects forbidden roles to /access-denied', () => {
      setup(true);
      const result = runGuard(roleGuard('Owner')) as UrlTree;
      expect(result).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(result)).toBe('/access-denied');
    });

    it('redirects unauthenticated users to /sign-in', () => {
      setup(false);
      const result = runGuard(roleGuard('Owner'), '/users') as UrlTree;
      expect(TestBed.inject(Router).serializeUrl(result)).toBe('/sign-in?returnUrl=%2Fusers');
    });
  });

  describe('landingGuard', () => {
    it('sends managers to /dashboard', () => {
      setup(true);
      const result = runGuard(landingGuard, '/') as UrlTree;
      expect(TestBed.inject(Router).serializeUrl(result)).toBe('/dashboard');
    });
  });
});
