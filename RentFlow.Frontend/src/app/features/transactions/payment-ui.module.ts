import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.nodule';
import { TransactionCardComponent } from '../../modules/transactions/shared/transaction-card.component';
import { RecordPaymentDialogComponent } from '../../modules/transactions/record/record-payment-dialog.component';
import { ResolveTransactionDialogComponent } from '../../modules/transactions/resolve/resolve-transaction-dialog.component';
import { ChangeCurrencyDialogComponent } from '../../modules/transactions/change-currency/change-currency-dialog.component';
import { ContractPaymentsComponent } from '../../modules/transactions/contract-payments/contract-payments.component';
import { TransactionsSwitchComponent } from '../../modules/transactions/shared/transactions-switch.component';
import { RecordRefundDialogComponent } from '../../modules/refunds/record/record-refund-dialog.component';
import { ResolveRefundDialogComponent } from '../../modules/refunds/resolve/resolve-refund-dialog.component';
import { RefundDetailsDialogComponent } from '../../modules/refunds/details/refund-details-dialog.component';
import { RefundCardComponent } from '../../modules/refunds/shared/refund-card.component';


/** Payments and refunds are used together (contract and sale details, the transaction screens), so they live in one module. */
const PARTS = [
    TransactionCardComponent,
    RecordPaymentDialogComponent,
    ResolveTransactionDialogComponent,
    ChangeCurrencyDialogComponent,
    ContractPaymentsComponent,
    TransactionsSwitchComponent,
    RecordRefundDialogComponent,
    ResolveRefundDialogComponent,
    RefundDetailsDialogComponent,
    RefundCardComponent,
];

@NgModule({
  declarations: PARTS,
  imports: [SharedModule],
  exports: PARTS,
})
export class PaymentsUiModule {}