import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { UserSettingsService } from '../../../core/services/user-settings.service';
import { SettingsService } from '../services/settings.service';
import { SettingsData } from '../settings.models';

@Component({
  selector: 'app-settings-page',
  standalone: false,
  templateUrl: './settings-page.component.html',
  styleUrl: './settings-page.component.css',
})
export class SettingsPageComponent {
  private readonly api = inject(SettingsService);
  private readonly userSettings = inject(UserSettingsService);

  readonly data = signal<SettingsData | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  private readonly load$ = new Subject<void>();

  constructor() {
    this.load$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api.get().pipe(
            catchError((err: HttpErrorResponse) => {
              this.error.set(
                err.status === 0
                  ? 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.'
                  : 'Postavke se nisu mogle učitati.',
              );
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((d) => {
        this.loading.set(false);
        if (!d) return;

        this.data.set(d);
        this.userSettings.apply(d.preferences); // the screens and the page always agree with the server
      });

    this.load$.next();
  }

  retry(): void {
    this.load$.next();
  }
}