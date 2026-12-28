import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { unsavedChangesGuard } from '../../core/guards/unsaved-changes.guard';
import { SharedModule } from '../../shared/shared.nodule';
import { ContractsUiModule } from '../contracts/contracts-ui.module';
import { RequestsUiModule } from '../requests/requests-ui.module';
import { SalesUiModule } from '../sales/sales-ui.module';
import { PropertyWizardComponent } from '../../modules/properties/wizard/property-wizard.component';
import { PropertyStepBasicComponent } from '../../modules/properties/wizard/steps/basic/property-step-basic.component';
import { PropertyStepLocationComponent } from '../../modules/properties/wizard/steps/location/property-step-location.component';
import { PropertyStepFeaturesComponent } from '../../modules/properties/wizard/steps/features/property-step-features.component';
import { PropertyStepDetailsComponent } from '../../modules/properties/wizard/steps/details/property-step-details.component';
import { PropertyStepPhotosComponent } from '../../modules/properties/wizard/steps/photos/property-step-photos.component';
import { PropertyStepPublishComponent } from '../../modules/properties/wizard/steps/publish-step/property-step-publish.component';
import { MyPropertiesComponent } from '../../modules/properties/list/my-properties.component';
import { PropertyEditComponent } from '../../modules/properties/edit/property-edit.component';
import { WizardStepComponent } from '../../modules/properties/wizard/shared/wizard-step.component';
import { StepPlaceholderComponent } from '../../modules/properties/wizard/shared/step-placeholder.component';
import { PropertyPhotosDialogComponent } from '../../modules/properties/edit/property-photos-dialog.component';
import { PropertyStatsComponent } from '../../modules/properties/edit/property-stats.component';
import { wizardStepGuard } from '../../modules/properties/wizard/wizard-step.guard';


const title = { title: 'Nekretnine' };

const routes: Routes = [
  // the wizard MUST come before ":id", otherwise "new" would be read as a property id
  {
    path: 'new',
    component: PropertyWizardComponent,
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'basic-info' },
      { path: 'basic-info', data: title, component: PropertyStepBasicComponent },
      { path: 'location', canActivate: [wizardStepGuard(1)], data: title, component: PropertyStepLocationComponent },
      { path: 'features', canActivate: [wizardStepGuard(2)], data: title, component: PropertyStepFeaturesComponent },
      { path: 'details', canActivate: [wizardStepGuard(3)], data: title, component: PropertyStepDetailsComponent },
      { path: 'photos', canActivate: [wizardStepGuard(4)], data: title, component: PropertyStepPhotosComponent },
      { path: 'publish', canActivate: [wizardStepGuard(5)], data: title, component: PropertyStepPublishComponent },
    ],
  },
  { path: '', pathMatch: 'full', data: title, component: MyPropertiesComponent },
  { path: ':id', canDeactivate: [unsavedChangesGuard], data: title, component: PropertyEditComponent },
];

@NgModule({
  declarations: [
    PropertyWizardComponent,
    WizardStepComponent,
    StepPlaceholderComponent,
    PropertyStepBasicComponent,
    PropertyStepLocationComponent,
    PropertyStepFeaturesComponent,
    PropertyStepDetailsComponent,
    PropertyStepPhotosComponent,
    PropertyStepPublishComponent,
    MyPropertiesComponent,
    PropertyEditComponent,
    PropertyPhotosDialogComponent,
    PropertyStatsComponent,
  ],
  imports: [SharedModule, RequestsUiModule, ContractsUiModule, SalesUiModule, RouterModule.forChild(routes)],
})
export class PropertiesModule {}