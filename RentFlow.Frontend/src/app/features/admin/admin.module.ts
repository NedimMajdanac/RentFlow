import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { AdminDashboardComponent } from '../../modules/admin/admin-dashboard.component';

const routes: Routes = [{ path: '', data: { title: 'Admin dashboard' }, component: AdminDashboardComponent }];

@NgModule({
  declarations: [AdminDashboardComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AdminModule {}