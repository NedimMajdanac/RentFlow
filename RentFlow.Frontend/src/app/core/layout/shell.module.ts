import { NgModule } from '@angular/core';
import { SharedModule } from '../../shared/shared.nodule';
import { ShellComponent } from './shell.component';

@NgModule({
  declarations: [ShellComponent],
  imports: [SharedModule],
})
export class ShellModule {}