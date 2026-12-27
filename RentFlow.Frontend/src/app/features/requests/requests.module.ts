import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.nodule';
import { RequestsUiModule } from './requests-ui.module';
import { MyRequestsComponent } from '../../modules/requests/my/my-requests.component';
import { ReceivedRequestsPageComponent } from '../../modules/requests/received/received-requests-page.component';

const routes: Routes = [
  { path: '', pathMatch: 'full', data: { title: 'Moji zahtjevi' }, component: MyRequestsComponent },
  { path: 'received', data: { title: 'Primljeni zahtjevi' }, component: ReceivedRequestsPageComponent },
];

@NgModule({
  declarations: [MyRequestsComponent, ReceivedRequestsPageComponent],
  imports: [SharedModule, RequestsUiModule, RouterModule.forChild(routes)],
})
export class RequestsModule {}