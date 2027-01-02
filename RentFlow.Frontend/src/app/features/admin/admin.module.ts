import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AdminPanelComponent } from '../../modules/admin/panel/admin-panel.component';
import { AdminUsersComponent } from '../../modules/admin/users/admin-users.component';
import { AdminListingsComponent } from '../../modules/admin/listings/admin-listings.component';
import { AdminRequestsComponent } from '../../modules/admin/requests/admin-requests.component';
import { AdminConfirmDialogComponent } from '../../modules/admin/shared/admin-confirm-dialog.component';
import { SharedModule } from '../../shared/shared.nodule';
import { AdminAgreementsComponent } from '../../modules/admin/agreements/admin-agreements.component';
import { AdminTransactionsComponent } from '../../modules/admin/transactions/admin-transactions.component';
import { AdminActivityComponent } from '../../modules/admin/activity/admin-activity.component';
import { ActivityUserPickerComponent } from '../../modules/admin/activity/activity-user-picker.component';

const routes: Routes = [
  {
    path: '',
    component: AdminPanelComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'users' },
      { path: 'users', data: { title: 'Admin panel' }, component: AdminUsersComponent },
      { path: 'listings', data: { title: 'Admin panel' }, component: AdminListingsComponent },
      { path: 'requests', data: { title: 'Admin panel' }, component: AdminRequestsComponent },
      { path: 'agreements', data: { title: 'Admin panel' }, component: AdminAgreementsComponent },
      { path: 'transactions', data: { title: 'Admin panel' }, component: AdminTransactionsComponent },
      { path: 'activity', data: { title: 'Admin panel' }, component: AdminActivityComponent },
    ],
  },
];

@NgModule({
  declarations: [
    AdminPanelComponent,
    AdminUsersComponent,
    AdminListingsComponent,
    AdminRequestsComponent,
    AdminAgreementsComponent,
    AdminTransactionsComponent,
    AdminActivityComponent,
    ActivityUserPickerComponent,
    AdminConfirmDialogComponent,
  ],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AdminModule {}