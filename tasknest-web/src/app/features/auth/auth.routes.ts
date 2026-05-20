import { Routes } from '@angular/router';
import { AuthLayoutComponent } from '../../layouts/auth-layout/auth-layout.component';
import { redirectIfAuthenticated } from '../../core/auth/auth.guard';

export const AUTH_ROUTES: Routes = [
  {
    path: '',
    component: AuthLayoutComponent,
    canActivate: [redirectIfAuthenticated],
    children: [
      {
        path: 'login',
        loadComponent: () =>
          import('./pages/login.page').then(m => m.LoginPage),
      },
      {
        path: 'register',
        loadComponent: () =>
          import('./pages/register-tenant.page').then(m => m.RegisterTenantPage),
      },
      {
        path: 'accept-invitation/:token',
        loadComponent: () =>
          import('./pages/accept-invitation.page').then(m => m.AcceptInvitationPage),
        // Davet kabul sayfası token varken de açılmalı
        canActivate: [],
      },
      { path: '', redirectTo: 'login', pathMatch: 'full' },
    ],
  },
];
