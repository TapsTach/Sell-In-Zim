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
        path: 'inventory',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'StockClerk')],
        loadComponent: () =>
          import('./features/inventory/inventory-list').then((m) => m.InventoryList),
      },
      {
        path: 'inventory/:id',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'StockClerk')],
        loadComponent: () =>
          import('./features/inventory/product-stock').then((m) => m.ProductStock),
      },
      {
        path: 'marketplace',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/marketplace/marketplace-controls').then((m) => m.MarketplaceControls),
      },
      {
        path: 'customers',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'Cashier')],
        loadComponent: () =>
          import('./features/customers/customer-list').then((m) => m.CustomerList),
      },
      {
        path: 'customers/new',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/customers/customer-form').then((m) => m.CustomerForm),
      },
      {
        path: 'customers/:id/edit',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/customers/customer-form').then((m) => m.CustomerForm),
      },
      {
        path: 'customers/:id',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'Cashier')],
        loadComponent: () =>
          import('./features/customers/customer-detail').then((m) => m.CustomerDetail),
      },
      {
        path: 'pos',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'Cashier')],
        loadComponent: () => import('./features/sales/pos').then((m) => m.Pos),
      },
      {
        path: 'sales',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'Cashier')],
        loadComponent: () => import('./features/sales/sales-list').then((m) => m.SalesList),
      },
      {
        path: 'sales/:id',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager', 'Cashier')],
        loadComponent: () => import('./features/sales/sale-detail').then((m) => m.SaleDetail),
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
        path: 'reports',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () => import('./features/reports/reports-home').then((m) => m.ReportsHome),
      },
      {
        path: 'reports/sales',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () => import('./features/reports/sales-report').then((m) => m.SalesReport),
      },
      {
        path: 'reports/sales-by-payment-method',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/reports/sales-by-payment-method').then((m) => m.SalesByPaymentMethod),
      },
      {
        path: 'reports/inventory-on-hand',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () =>
          import('./features/reports/inventory-on-hand').then((m) => m.InventoryOnHand),
      },
      {
        path: 'reports/low-stock',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () => import('./features/reports/low-stock').then((m) => m.LowStock),
      },
      {
        path: 'reports/top-selling',
        canActivate: [roleGuard('Owner', 'Administrator', 'Manager')],
        loadComponent: () => import('./features/reports/top-selling').then((m) => m.TopSelling),
      },
      {
        path: 'access-denied',
        loadComponent: () => import('./features/auth/access-denied').then((m) => m.AccessDenied),
      },
    ],
  },

  { path: '**', redirectTo: '' },
];
