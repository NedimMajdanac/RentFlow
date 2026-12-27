import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { myAuthGuard } from '../../core/guards/my-auth-guard';
import { SharedModule } from '../../shared/shared.nodule';
import { LoginSuccessComponent } from '../../modules/auth/login-success/login-success.component';
import { LoginComponent } from '../../modules/auth/login/login.component';
import { RegisterComponent } from '../../modules/auth/register/register.component';

const routes: Routes = [
  { path: 'login', canActivate: [myAuthGuard], component: LoginComponent },
  { path: 'register', canActivate: [myAuthGuard], component: RegisterComponent },
  { path: 'login-success', canActivate: [myAuthGuard], component: LoginSuccessComponent },
];

@NgModule({
  declarations: [LoginComponent, RegisterComponent, LoginSuccessComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AuthModule {}