import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { TransactionsPageComponent } from '../../modules/transactions/list/transactions-page.component';
import { RefundsPageComponent } from '../../modules/refunds/list/refunds-page.component';
import { PaymentsUiModule } from './payment-ui.module';

const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Transakcije' }, component: TransactionsPageComponent },
  { path: 'refunds', data: { title: 'Transakcije' }, component: RefundsPageComponent },
];

@NgModule({
  declarations: [TransactionsPageComponent, RefundsPageComponent],
  imports: [SharedModule, PaymentsUiModule, RouterModule.forChild(routes)],
})
export class TransactionsModule {}