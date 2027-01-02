import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { DashboardPageComponent } from '../../modules/dashboard/page/dashboard-page.component';
import { DashStatComponent } from '../../modules/dashboard/shared/dash-stat.component';
import { DashRequestsComponent } from '../../modules/dashboard/shared/dash-requests.component';
import { DashAgreementsComponent } from '../../modules/dashboard/shared/dash-agreements.component';
import { DashOwnerComponent } from '../../modules/dashboard/owner/dash-owner.component';
import { DashParticipantComponent } from '../../modules/dashboard/participant/dash-participant.component';
import { DashFinanceComponent } from '../../modules/dashboard/finance/dash-finance.component';
import { SharedModule } from '../../shared/shared.nodule';


const routes: Routes = [{ path: '', pathMatch: 'full', data: { title: 'Pregled' }, component: DashboardPageComponent }];

@NgModule({
  declarations: [
    DashboardPageComponent,
    DashStatComponent,
    DashRequestsComponent,
    DashAgreementsComponent,
    DashOwnerComponent,
    DashParticipantComponent,
    DashFinanceComponent,
  ],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class DashboardModule {}