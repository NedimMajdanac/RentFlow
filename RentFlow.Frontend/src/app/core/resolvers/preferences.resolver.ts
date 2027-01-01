import { inject } from '@angular/core';
import { ResolveFn } from '@angular/router';
import { Preferences, UserSettingsService } from '../services/user-settings.service';

/**
 * Loads the preferences when the signed-in area is entered, and lets the navigation go on only after the answer is in.
 * The guard of the route runs first, so nothing is requested for a person who is not signed in.
 */
export const preferencesResolver: ResolveFn<Preferences | null> = () => inject(UserSettingsService).load();