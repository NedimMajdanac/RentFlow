import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SettingsPageComponent } from '../../modules/settings/page/settings-page.component';
import { PreferencesCardComponent } from '../../modules/settings/preferences/preferences-card.component';
import { AccountCardComponent } from '../../modules/settings/account/account-card.component';
import { PasswordCardComponent } from '../../modules/settings/security/password-card.component';
import { SessionsCardComponent } from '../../modules/settings/security/sessions-card.component';
import { ApplicationCardComponent } from '../../modules/settings/application/application-card.component';
import { SharedModule } from '../../shared/shared.nodule';


const routes: Routes = [{ path: '', pathMatch: 'full', data: { title: 'Postavke' }, component: SettingsPageComponent }];

@NgModule({
  declarations: [
    SettingsPageComponent,
    PreferencesCardComponent,
    AccountCardComponent,
    PasswordCardComponent,
    SessionsCardComponent,
    ApplicationCardComponent,
  ],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class SettingsModule {}