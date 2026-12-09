import { Routes } from '@angular/router';
import { guestGuard, ownerGuard, superAdminGuard } from './core/guards/auth.guards';
import { AppShellComponent } from './core/layout/app-shell.component';
import { LoginComponent } from './features/auth/login.component';
import { RegisterComponent } from './features/auth/register.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent, canActivate: [guestGuard] },
  { path: 'register', component: RegisterComponent, canActivate: [guestGuard] },
  {
    path: 'superadmin',
    canActivate: [superAdminGuard],
    loadComponent: () =>
      import('./features/superadmin/superadmin.component').then((m) => m.SuperAdminComponent),
  },
  {
    path: 'register/:token',
    loadComponent: () =>
      import('./features/public-registration/public-registration.component').then(
        (m) => m.PublicRegistrationComponent,
      ),
  },
  {
    path: '',
    component: AppShellComponent,
    canActivate: [ownerGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        data: { title: 'Dashboard' },
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'properties',
        data: { title: 'Properties' },
        loadComponent: () =>
          import('./features/properties/properties.component').then((m) => m.PropertiesComponent),
      },
      {
        path: 'rooms',
        data: { title: 'Rooms & Beds' },
        loadComponent: () =>
          import('./features/rooms/rooms.component').then((m) => m.RoomsComponent),
      },
      {
        path: 'tenants',
        data: { title: 'Tenants' },
        loadComponent: () =>
          import('./features/tenants/tenants.component').then((m) => m.TenantsComponent),
      },
      {
        path: 'rent',
        data: { title: 'Rent & Payments' },
        loadComponent: () =>
          import('./features/rent/rent.component').then((m) => m.RentComponent),
      },
      {
        path: 'expenses',
        data: { title: 'Expenses' },
        loadComponent: () =>
          import('./features/expenses/expenses.component').then((m) => m.ExpensesComponent),
      },
      {
        path: 'reports',
        data: { title: 'Reports & Analytics' },
        loadComponent: () =>
          import('./features/reports/reports.component').then((m) => m.ReportsComponent),
      },
      {
        path: 'subscription',
        data: { title: 'Subscription & Billing' },
        loadComponent: () =>
          import('./features/subscription/subscription.component').then(
            (m) => m.SubscriptionComponent,
          ),
      },
      {
        path: 'settings',
        data: { title: 'Settings' },
        loadComponent: () =>
          import('./features/settings/settings.component').then((m) => m.SettingsComponent),
      },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
