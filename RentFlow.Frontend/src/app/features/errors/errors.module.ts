import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { ForbiddenComponent } from '../../modules/errors/forbidden.component';

const routes: Routes = [{ path: '', data: { title: 'Pristup odbijen' }, component: ForbiddenComponent }];

@NgModule({
  declarations: [ForbiddenComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class ErrorsModule {}