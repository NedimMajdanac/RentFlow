import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { PlaceholderComponent } from './placeholder.component';

// the title comes from the route that loads this module (see AppRoutingModule)
const routes: Routes = [{ path: '', component: PlaceholderComponent }];

@NgModule({
  declarations: [PlaceholderComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class PlaceholderModule {}