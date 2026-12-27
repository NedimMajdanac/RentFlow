import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.nodule';
import { SalesListComponent } from '../../modules/sales/list/sales-list.component';
import { SalePriceDialogComponent } from '../../modules/sales/price/sale-price-dialog.component';

@NgModule({
  declarations: [SalesListComponent, SalePriceDialogComponent],
  imports: [SharedModule],
  exports: [SalesListComponent, SalePriceDialogComponent],
})
export class SalesUiModule {}