import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.nodule';
import { ContractsUiModule } from '../contracts/contracts-ui.module';
import { SalesUiModule } from '../sales/sales-ui.module';
import { ReceivedRequestsComponent } from '../../modules/requests/received/received-requests.component';
import { RequestDecisionDialogComponent } from '../../modules/requests/received/request-decision-dialog.component';
import { SendRequestDialogComponent } from '../../modules/requests/send/send-request-dialog.component';
import { RequestsSwitchComponent } from '../../modules/requests/shared/requests-switch.component';

/** The decision dialog creates contracts and sales, so it needs the dialogs of those two modules. */
@NgModule({
  declarations: [ReceivedRequestsComponent, RequestDecisionDialogComponent, SendRequestDialogComponent, RequestsSwitchComponent],
  imports: [SharedModule, ContractsUiModule, SalesUiModule],
  exports: [ReceivedRequestsComponent, SendRequestDialogComponent, RequestsSwitchComponent],
})
export class RequestsUiModule {}