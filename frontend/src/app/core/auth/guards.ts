import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Role } from './auth-api';
import { AuthStore } from './auth-store';

/** Blocks unauthenticated access; preserves the intended destination as returnUrl. */
export const authGuard: CanActivateFn = (_route, state) => {
  const store = inject(AuthStore);
  const router = inject(Router);
  return store.isAuthenticated()
    ? true
    : router.createUrlTree(['/sign-in'], { queryParams: { returnUrl: state.url } });
};

/** Deny-by-default role gate: wrong role lands on /access-denied. */
export function roleGuard(...roles: Role[]): CanActivateFn {
  return (_route, state) => {
    const store = inject(AuthStore);
    const router = inject(Router);
    if (!store.isAuthenticated()) {
      return router.createUrlTree(['/sign-in'], { queryParams: { returnUrl: state.url } });
    }
    const role = store.role();
    return role !== null && roles.includes(role)
      ? true
      : router.createUrlTree(['/access-denied']);
  };
}

/** Redirects the bare authenticated root to the landing experience for the user's role. */
export const landingGuard: CanActivateFn = () => {
  const store = inject(AuthStore);
  const router = inject(Router);
  return router.parseUrl(store.landingPath());
};
