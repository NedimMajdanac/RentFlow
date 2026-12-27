import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { ContractsUiModule } from './contracts-ui.module';
import { ContractsPageComponent } from '../../modules/contracts/list/contracts-page.component';
import { ContractDetailsComponent } from '../../modules/contracts/details/contract-details.component';
import { PaymentsUiModule } from '../transactions/payment-ui.module';

const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Ugovori' }, component: ContractsPageComponent },
  { path: ':id', data: { title: 'Ugovori' }, component: ContractDetailsComponent },
];

@NgModule({
  declarations: [ContractsPageComponent, ContractDetailsComponent],
  imports: [SharedModule, ContractsUiModule, PaymentsUiModule, RouterModule.forChild(routes)],
})
export class ContractsModule {}