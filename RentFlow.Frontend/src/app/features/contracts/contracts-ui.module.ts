import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.nodule';
import { ContractDocumentCardComponent } from '../../modules/contracts/document/contract-document-card.component';
import { ContractsListComponent } from '../../modules/contracts/list/contracts-list.component';
import { ContractsSwitchComponent } from '../../modules/contracts/shared/contracts-switch.component';
import { ContractTermsDialogComponent } from '../../modules/contracts/terms/contract-terms-dialog.component';

/** Contract parts used outside the contract screens. No routes here, so importing it never adds any. */
@NgModule({
  declarations: [ContractsListComponent, ContractsSwitchComponent, ContractTermsDialogComponent, ContractDocumentCardComponent],
  imports: [SharedModule],
  exports: [ContractsListComponent, ContractsSwitchComponent, ContractTermsDialogComponent, ContractDocumentCardComponent],
})
export class ContractsUiModule {}