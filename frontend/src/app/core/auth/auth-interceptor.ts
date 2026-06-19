import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { from, switchMap, catchError, throwError } from 'rxjs';
import { AuthStore } from './auth-store';

/** Endpoints whose 401s must never trigger a refresh loop. */
function isAuthFlowEndpoint(url: string): boolean {
  return url.includes('/auth/sign-in') || url.includes('/auth/refresh');
}

function withBearer(req: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  return token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
}

/**
 * Attaches the bearer token to every request. On a 401 it attempts exactly one
 * session refresh and retries; if the refresh fails it redirects to /sign-in
 * preserving the user's intended destination as returnUrl.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const store = inject(AuthStore);
  const router = inject(Router);

  return next(withBearer(req, store.accessToken())).pipe(
    catchError((error: unknown) => {
      const is401 = error instanceof HttpErrorResponse && error.status === 401;
      if (!is401 || isAuthFlowEndpoint(req.url) || !store.isAuthenticated()) {
        return throwError(() => error);
      }

      return from(store.refreshSession()).pipe(
        switchMap((refreshed) => {
          if (!refreshed) {
            store.clearSession();
            void router.navigate(['/sign-in'], { queryParams: { returnUrl: router.url } });
            return throwError(() => error);
          }
          return next(withBearer(req, store.accessToken()));
        }),
      );
    }),
  );
};
