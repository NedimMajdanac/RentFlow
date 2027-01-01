import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { Preferences } from '../../../core/services/user-settings.service';
import { ChangePasswordBody, SettingsData } from '../settings.models';

@Injectable({ providedIn: 'root' })
export class SettingsService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/settings`;

  get(): Observable<SettingsData> {
    return this.http.get<SettingsData>(this.base);
  }

  updatePreferences(body: Preferences): Observable<Preferences> {
    return this.http.put<Preferences>(`${this.base}/preferences`, body);
  }

  /** Afterwards every session has to sign in again. */
  changePassword(body: ChangePasswordBody): Observable<void> {
    return this.http.post<void>(`${this.base}/change-password`, body);
  }

  signOutEverywhere(): Observable<void> {
    return this.http.post<void>(`${this.base}/sign-out-everywhere`, {});
  }
}