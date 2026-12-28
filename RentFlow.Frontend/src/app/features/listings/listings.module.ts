import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { RequestsUiModule } from '../requests/requests-ui.module';
import { BrowseListingsComponent } from '../../modules/listings/browse/browse-listings.component';
import { ListingDetailsComponent } from '../../modules/listings/details/listing-details.component';

const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Nekretnine' }, component: BrowseListingsComponent },
  { path: ':id', data: { title: 'Nekretnine' }, component: ListingDetailsComponent },
];

@NgModule({
  declarations: [BrowseListingsComponent, ListingDetailsComponent],
  imports: [SharedModule, RequestsUiModule, RouterModule.forChild(routes)],
})
export class ListingsModule {}