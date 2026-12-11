import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

// Pages are lazy-loaded: each one is only downloaded when the user first visits it.
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'groups' },
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Log in · Quites',
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'Create account · Quites',
    loadComponent: () => import('./features/auth/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'verify-email',
    canActivate: [guestGuard],
    title: 'Confirm your email · Quites',
    loadComponent: () => import('./features/auth/verify-email-page').then((m) => m.VerifyEmailPage),
  },
  {
    path: 'forgot-password',
    canActivate: [guestGuard],
    title: 'Forgot password · Quites',
    loadComponent: () =>
      import('./features/auth/forgot-password-page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'settings',
    canActivate: [authGuard],
    title: 'Settings · Quites',
    loadComponent: () => import('./features/settings/settings-page').then((m) => m.SettingsPage),
  },
  {
    path: 'groups',
    canActivate: [authGuard],
    title: 'My groups · Quites',
    loadComponent: () => import('./features/groups/groups-page').then((m) => m.GroupsPage),
  },
  {
    path: 'groups/:groupId',
    canActivate: [authGuard],
    title: 'Group · Quites',
    loadComponent: () =>
      import('./features/groups/group-detail-page').then((m) => m.GroupDetailPage),
  },
  {
    // The invite link shared on WhatsApp. Not guarded: logged out, it saves the invite and goes to log in.
    path: 'join/:code',
    title: 'Join a group · Quites',
    loadComponent: () => import('./features/join/join-page').then((m) => m.JoinPage),
  },
  {
    // Public pages linked from the Google Play listing (no login needed).
    path: 'privacy',
    title: 'Privacy · Quites',
    data: { page: 'privacy' },
    loadComponent: () => import('./features/legal/legal-page').then((m) => m.LegalPage),
  },
  {
    path: 'delete-account',
    title: 'Delete your account · Quites',
    data: { page: 'delete-account' },
    loadComponent: () => import('./features/legal/legal-page').then((m) => m.LegalPage),
  },
  { path: '**', redirectTo: 'groups' },
];
