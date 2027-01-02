import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { adminGuard } from './core/guards/admin.guard';
import { myAuthGuard } from './core/guards/my-auth-guard';
import { preferencesResolver } from './core/resolvers/preferences.resolver';
import { ShellComponent } from './core/layout/shell.component';

const PLACEHOLDERS: [path: string, title: string][] = [['help', 'Centar za pomoć']];

export const routes: Routes = [
  // ----- landing page -----
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () => import('./features/landing/landing.module').then((m) => m.LandingModule),
  },

  // ----- shell (sidebar + topbar): everything for a signed-in user -----
  {
    path: '',
    component: ShellComponent,
    canActivate: [myAuthGuard],
    resolve: { preferences: preferencesResolver },
    children: [
      { path: 'dashboard', loadChildren: () => import('./features/dashboard/dashboard.module').then((m) => m.DashboardModule) },
      { path: 'profile', loadChildren: () => import('./features/profile/profile.module').then((m) => m.ProfileModule) },
      { path: 'settings', loadChildren: () => import('./features/settings/settings.module').then((m) => m.SettingsModule) },
      {
        path: 'admin',
        canActivate: [adminGuard],
        loadChildren: () => import('./features/admin/admin.module').then((m) => m.AdminModule),
      },
      { path: 'forbidden', loadChildren: () => import('./features/errors/errors.module').then((m) => m.ErrorsModule) },
      { path: 'my-properties', loadChildren: () => import('./features/properties/properties.module').then((m) => m.PropertiesModule) },
      { path: 'listings', loadChildren: () => import('./features/listings/listings.module').then((m) => m.ListingsModule) },
      { path: 'requests', loadChildren: () => import('./features/requests/requests.module').then((m) => m.RequestsModule) },

      // sales MUST come before "contracts", otherwise "sales" would be read as a contract id
      { path: 'contracts/sales', loadChildren: () => import('./features/sales/sales.module').then((m) => m.SalesModule) },
      { path: 'contracts', loadChildren: () => import('./features/contracts/contracts.module').then((m) => m.ContractsModule) },

      { path: 'transactions/overview', loadChildren: () => import('./features/ledger/ledger.module').then((m) => m.LedgerModule) },
      { path: 'transactions', loadChildren: () => import('./features/transactions/transactions.module').then((m) => m.TransactionsModule) },

      ...PLACEHOLDERS.map(([path, title]) => ({
        path,
        data: { title },
        loadChildren: () => import('./core/layout/placeholder.module').then((m) => m.PlaceholderModule),
      })),
    ],
  },

  // ----- pages without the shell: /login, /register, /login-success -----
  // Mounted at an empty path AFTER the shell: the router tries the shell first, finds no match for these URLs
  // and goes on to this module.
  { path: '', loadChildren: () => import('./features/auth/auth.module').then((m) => m.AuthModule) },

  { path: '**', redirectTo: '' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule],
})
export class AppRoutingModule {}