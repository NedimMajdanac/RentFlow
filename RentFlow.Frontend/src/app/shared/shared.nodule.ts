import { CommonModule } from '@angular/common';
import { NgModule } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AmenityPickerComponent } from './ui/amenity-picker.component';
import { IconComponent } from './ui/icon.component';

/** What almost every screen needs: common directives, reactive forms, router links and the shared UI parts. */
@NgModule({
  declarations: [IconComponent, AmenityPickerComponent],
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  exports: [CommonModule, ReactiveFormsModule, RouterModule, IconComponent, AmenityPickerComponent],
})
export class SharedModule {}