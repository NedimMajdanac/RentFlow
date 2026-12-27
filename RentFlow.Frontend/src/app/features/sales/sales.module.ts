import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { ContractsUiModule } from '../contracts/contracts-ui.module';
import { SalesUiModule } from './sales-ui.module';
import { SalesPageComponent } from '../../modules/sales/list/sales-page.component';
import { SaleDetailsComponent } from '../../modules/sales/details/sale-details.component';
import { CompleteSaleDialogComponent } from '../../modules/sales/complete/complete-sale-dialog.component';
import { PaymentsUiModule } from '../transactions/payment-ui.module';

const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Ugovori' }, component: SalesPageComponent },
  { path: ':id', data: { title: 'Ugovori' }, component: SaleDetailsComponent },
];

@NgModule({
  declarations: [SalesPageComponent, SaleDetailsComponent, CompleteSaleDialogComponent],
  imports: [SharedModule, SalesUiModule, ContractsUiModule, PaymentsUiModule, RouterModule.forChild(routes)],
})
export class SalesModule {}