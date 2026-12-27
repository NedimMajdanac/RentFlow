import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { ProfileComponent } from '../../modules/profile/profile.component';

const routes: Routes = [{ path: '', data: { title: 'Moj profil' }, component: ProfileComponent }];

@NgModule({
  declarations: [ProfileComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class ProfileModule {}