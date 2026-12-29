import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { adminGuard } from '../../core/guards/admin.guard';
import { SharedModule } from '../../shared/shared.nodule';
import { LedgerPageComponent } from '../../modules/ledger/list/ledger-page.component';
import { LedgerEntryCardComponent } from '../../modules/ledger/shared/ledger-entry-card.component';
import { PaymentsUiModule } from '../transactions/payment-ui.module';


const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Transakcije', scope: 'mine' }, component: LedgerPageComponent },

  { path: 'all', canActivate: [adminGuard], data: { title: 'Transakcije', scope: 'all' }, component: LedgerPageComponent },
];

@NgModule({
  declarations: [LedgerPageComponent, LedgerEntryCardComponent],
  imports: [SharedModule, PaymentsUiModule, RouterModule.forChild(routes)],
})
export class LedgerModule {}