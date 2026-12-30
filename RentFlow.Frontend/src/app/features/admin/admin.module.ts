import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AdminPanelComponent } from '../../modules/admin/panel/admin-panel.component';
import { AdminUsersComponent } from '../../modules/admin/users/admin-users.component';
import { AdminListingsComponent } from '../../modules/admin/listings/admin-listings.component';
import { AdminRequestsComponent } from '../../modules/admin/requests/admin-requests.component';
import { AdminConfirmDialogComponent } from '../../modules/admin/shared/admin-confirm-dialog.component';
import { SharedModule } from '../../shared/shared.nodule';


const routes: Routes = [
  {
    path: '',
    component: AdminPanelComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'users' },
      { path: 'users', data: { title: 'Admin panel' }, component: AdminUsersComponent },
      { path: 'listings', data: { title: 'Admin panel' }, component: AdminListingsComponent },
      { path: 'requests', data: { title: 'Admin panel' }, component: AdminRequestsComponent },
    ],
  },
];

@NgModule({
  declarations: [
    AdminPanelComponent,
    AdminUsersComponent,
    AdminListingsComponent,
    AdminRequestsComponent,
    AdminConfirmDialogComponent,
  ],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AdminModule {}