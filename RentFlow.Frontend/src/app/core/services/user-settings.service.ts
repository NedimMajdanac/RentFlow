import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, of, tap } from 'rxjs';
import { environment } from '../../environments/environment.development';

export type ListViewMode = 'Cards' | 'List';

export interface Preferences {
  preferredCurrencyId: number | null;
  listView: ListViewMode;
}


@Injectable({ providedIn: 'root' })
export class UserSettingsService {
  private readonly http = inject(HttpClient);
  private readonly state = signal<Preferences | null>(null);

  readonly preferences = this.state.asReadonly();
  readonly preferredCurrencyId = computed(() => this.state()?.preferredCurrencyId ?? null);
  readonly listView = computed(() => this.state()?.listView ?? null);

  
  load(): Observable<Preferences | null> {
    this.state.set(null);
    return this.http.get<Preferences>(`${environment.apiUrl}/api/settings/preferences`).pipe(
      tap((p) => this.state.set(p)),
      catchError(() => of(null)),
    );
  }

  apply(preferences: Preferences): void {
    this.state.set(preferences);
  }

  clear(): void {
    this.state.set(null);
  }
}