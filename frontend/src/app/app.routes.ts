import { Routes } from '@angular/router';
import { authGuard, landingGuard, roleGuard } from './core/auth/guards';

export const routes: Routes = [
  // --- Auth screens (outside the shell) -------------------------------------
  {
    path: 'sign-in',
    loadComponent: () => import('./features/auth/sign-in').then((m) => m.SignIn),
  },
  {
    path: 'forgot-password',
    loadComponent: () => import('./features/auth/forgot-password').then((m) => m.ForgotPassword),
  },
  {
    path: 'reset-password',
    loadComponent: () => import('./features/auth/reset-password').then((m) => m.ResetPassword),
  },
  {
    path: 'activate',
    loadComponent: () => import('./features/auth/activate-account').then((m) => m.ActivateAccount),
  },

  // --- Authenticated shell (deny by default: everything behind authGuard) ---
  {
    path: '',
    loadComponent: () => import('./core/layout/shell').then((m) => m.Shell),
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', canActivate: [landingGuard], children: [] },
      {
        path: 'dashboard',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () => import('./features/dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'products',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'StockClerk')],
        loadComponent: () =>
          import('./features/products/product-list').then((m) => m.ProductList),
      },
      {
        path: 'products/new',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/products/product-form').then((m) => m.ProductForm),
      },
      {
        path: 'products/:id',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'StockClerk')],
        loadComponent: () =>
          import('./features/products/product-detail').then((m) => m.ProductDetail),
      },
      {
        path: 'business',
        canActivate: [roleGuard('Owner', 'Administrator')],
        loadComponent: () =>
          import('./features/business/business-profile').then((m) => m.BusinessProfileComponent),
      },
      {
        path: 'users',
        canActivate: [roleGuard('Owner', 'Administrator')],
        loadComponent: () => import('./features/users/user-list').then((m) => m.UserList),
      },
      {
        path: 'access-denied',
        loadComponent: () => import('./features/auth/access-denied').then((m) => m.AccessDenied),
      },
    ],
  },

  { path: '**', redirectTo: '' },
];
