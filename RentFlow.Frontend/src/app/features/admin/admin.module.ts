import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { AdminPanelComponent } from '../../modules/admin/panel/admin-panel.component';
import { AdminUsersComponent } from '../../modules/admin/users/admin-users.component';

const routes: Routes = [
  {
    path: '',
    component: AdminPanelComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'users' },
      { path: 'users', data: { title: 'Admin panel' }, component: AdminUsersComponent },
    ],
  },
];

@NgModule({
  declarations: [AdminPanelComponent, AdminUsersComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AdminModule {}