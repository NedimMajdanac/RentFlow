import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { AppRoutingModule } from './app-routing.module';
import { ShellModule } from './core/layout/shell.module';
import { provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { forbiddenInterceptor } from './core/http/forbidden.interceptor';

import { routes } from './app-routing.module';
import { authInterceptor } from './core/http/auth.interceptor';
import { App } from './app';


@NgModule({
  declarations: [App],
  imports: [BrowserModule, AppRoutingModule, ShellModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([authInterceptor])),
    provideHttpClient(withInterceptors([authInterceptor, forbiddenInterceptor])),
    provideRouter(routes),
    provideHttpClient(withInterceptors([])),
  ],
  bootstrap: [App],
})
export class AppModule {}