import { Routes } from '@angular/router';

import { myAuthGuard } from './core/guards/my-auth-guard';
import { adminGuard } from './core/guards/admin.guard';
import { WIZARD_STEPS } from './modules/properties/wizard/property-wizard.config';
import { wizardStepGuard } from './modules/properties/wizard/wizard-step.guard';
import { unsavedChangesGuard } from './core/guards/unsaved-changes.guard';

const PLACEHOLDERS: [path: string, title: string][] = [
  ['dashboard', 'Pregled'],
  ['my-properties', 'Moje nekretnine'],
  ['listings', 'Pregledaj nekretnine'],
  ['requests', 'Moji zahtjevi'],
  ['transactions', 'Transakcije'],
  ['contracts', 'Ugovori'],
  ['settings', 'Postavke'],
  ['help', 'Centar za pomoć'],
];


export const routes: Routes = [
  // ==================== Public ====================
  {
    path: '',
    pathMatch: 'full', 
    loadComponent: () => import('./modules/public/landing/landing.component').then((m) => m.LandingComponent),
  },
  {
    path: 'login',
    canActivate: [myAuthGuard],
    loadComponent: () => import('./modules/auth/login/login.component').then((m) => m.LoginComponent),
  },
  {
    path: 'register',
    canActivate: [myAuthGuard],
    loadComponent: () => import('./modules/auth/register/register.component').then((m) => m.RegisterComponent),
  },

  {
    path: 'login-success',
    canActivate: [myAuthGuard],
    loadComponent: () =>
      import('./modules/auth/login-success/login-success.component').then((m) => m.LoginSuccessComponent),
  },

  // ====================  (sidebar + topbar) ====================
  {
    path: '',
    canActivate: [myAuthGuard], 
    loadComponent: () => import('./core/layout/shell.component').then((m) => m.ShellComponent),
    children: [
      // ----- profile -----
      {
        path: 'profile',
        data: { title: 'Moj profil' },
        loadComponent: () => import('./modules/profile/profile.component').then((m) => m.ProfileComponent),
      },

      // ----- admin -----
      {
        path: 'admin',
        canActivate: [adminGuard],
        data: { title: 'Admin dashboard' },
        loadComponent: () =>
          import('./modules/admin/admin-dashboard.component').then((m) => m.AdminDashboardComponent),
      },

      // ----- 403 -----
      {
        path: 'forbidden',
        data: { title: 'Pristup odbijen' },
        loadComponent: () => import('./modules/errors/forbidden.component').then((m) => m.ForbiddenComponent),
      },

      // ----- wizard -----
      {
        path: 'my-properties/new',
        loadComponent: () =>
          import('./modules/properties/wizard/property-wizard.component').then((m) => m.PropertyWizardComponent),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'basic-info' },

          {
            path: 'basic-info', // step 1
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/basic/property-step-basic.component').then(
                (m) => m.PropertyStepBasicComponent,
              ),
          },
          {
            path: 'location', // step 2
            canActivate: [wizardStepGuard(1)],
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/location/property-step-location.component').then(
                (m) => m.PropertyStepLocationComponent,
              ),
          },
          {
            path: 'features', // step 3
            canActivate: [wizardStepGuard(2)],
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/features/property-step-features.component').then(
                (m) => m.PropertyStepFeaturesComponent,
              ),
          },
          {
            path: 'details', // step 4
            canActivate: [wizardStepGuard(3)],
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/details/property-step-details.component').then(
                (m) => m.PropertyStepDetailsComponent,
              ),
          },
          {
            path: 'photos', 
            canActivate: [wizardStepGuard(4)],
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/photos/property-step-photos.component').then(
                (m) => m.PropertyStepPhotosComponent,
              ),
          },
          {
            path: 'publish', // step 6
            canActivate: [wizardStepGuard(5)],
            data: { title: 'Nekretnine' },
            loadComponent: () =>
              import('./modules/properties/wizard/steps/publish-step/property-step-publish.component').then(
                (m) => m.PropertyStepPublishComponent,
              ),
          },
        ],
      },
      {
        path: 'my-properties',
        data: { title: 'Nekretnine' },
        loadComponent: () =>
          import('./modules/properties/list/my-properties.component').then((m) => m.MyPropertiesComponent),
      },
      {
        path: 'my-properties/:id',
        canDeactivate: [unsavedChangesGuard],
        data: { title: 'Nekretnine' },
        loadComponent: () =>
          import('./modules/properties/edit/property-edit.component').then((m) => m.PropertyEditComponent),
      },
      {
        path: 'listings',
        data: { title: 'Nekretnine' },
        loadComponent: () =>
          import('./modules/listings/browse/browse-listings.component').then((m) => m.BrowseListingsComponent),
      },
      {
        path: 'listings/:id',
        data: { title: 'Nekretnine' },
        loadComponent: () =>
          import('./modules/listings/details/listing-details.component').then((m) => m.ListingDetailsComponent),
      },
      {
        path: 'requests',
        data: { title: 'Moji zahtjevi' },
        loadComponent: () =>
          import('./modules/requests/my/my-requests.component').then((m) => m.MyRequestsComponent),
      },
      {
        path: 'requests/received',
        data: { title: 'Primljeni zahtjevi' },
        loadComponent: () =>
          import('./modules/requests/received/received-requests-page.component').then(
            (m) => m.ReceivedRequestsPageComponent,
          ),
      },
      {
        path: 'contracts/sales',
        data: { title: 'Ugovori' },
        loadComponent: () => import('./modules/sales/list/sales-page.component').then((m) => m.SalesPageComponent),
      },
      {
        path: 'contracts/sales/:id',
        data: { title: 'Ugovori' },
        loadComponent: () =>
          import('./modules/sales/details/sale-details.component').then((m) => m.SaleDetailsComponent),
      },
      {
        path: 'contracts',
        data: { title: 'Ugovori' },
        loadComponent: () =>
          import('./modules/contracts/list/contracts-page.component').then((m) => m.ContractsPageComponent),
      },
      {
        path: 'contracts/:id',
        data: { title: 'Ugovori' },
        loadComponent: () =>
          import('./modules/contracts/details/contract-details.component').then((m) => m.ContractDetailsComponent),
      },

      {
        path: 'transactions',
        data: { title: 'Transakcije' },
        loadComponent: () =>
          import('./modules/transactions/list/transactions-page.component').then((m) => m.TransactionsPageComponent),
      },
      {
        path: 'transactions/refunds',
        data: { title: 'Transakcije' },
        loadComponent: () =>
          import('./modules/refunds/list/refunds-page.component').then((m) => m.RefundsPageComponent),
      },

      ...PLACEHOLDERS.map(([path, title]) => ({
        path,
        data: { title },
        loadComponent: () => import('./core/layout/placeholder.component').then((m) => m.PlaceholderComponent),
      })),
    ],
  },

  { path: '**', redirectTo: '' },
];