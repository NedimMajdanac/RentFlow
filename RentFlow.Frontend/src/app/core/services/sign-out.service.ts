import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { UserSettingsService } from './user-settings.service';

const TOKEN_KEYS = ['accessToken', 'refreshToken'];

@Injectable({ providedIn: 'root' })
export class SignOutService {
  private readonly router = inject(Router);
  private readonly settings = inject(UserSettingsService);

  signOut(): void {
    for (const key of TOKEN_KEYS) localStorage.removeItem(key);
    this.settings.clear();
    void this.router.navigate(['/login']);
  }
}