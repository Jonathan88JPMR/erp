import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    loadComponent: () => import('./modules/auth/login').then((m) => m.Login),
  },
  {
    path: '',
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        loadComponent: () =>
          import('./modules/dashboard/dashboard').then((m) => m.Dashboard),
      },
      {
        path: 'contabilidad',
        loadComponent: () =>
          import('./modules/accounting/accounting').then((m) => m.Accounting),
      },
      {
        path: 'finanzas',
        loadComponent: () =>
          import('./modules/finance/finance').then((m) => m.Finance),
      },
      {
        path: 'logistica',
        loadComponent: () =>
          import('./modules/logistics/logistics').then((m) => m.Logistics),
      },
      {
        path: 'rrhh',
        loadComponent: () => import('./modules/hr/hr').then((m) => m.Hr),
      },
      {
        path: 'tesoreria',
        loadComponent: () =>
          import('./modules/treasury/treasury').then((m) => m.Treasury),
      },
      {
        path: 'ventas',
        loadComponent: () =>
          import('./modules/sales/sales').then((m) => m.Sales),
      },
      {
        path: 'ventas/documento/:id',
        loadComponent: () =>
          import('./modules/sales/invoice-print').then((m) => m.InvoicePrint),
      },
      {
        path: 'crm',
        loadComponent: () => import('./modules/crm/crm').then((m) => m.Crm),
      },
      {
        path: 'sistemas',
        loadComponent: () =>
          import('./modules/systems/systems').then((m) => m.Systems),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
