import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { formatDateOnly } from '../../../core/utils/date-utils';
import { DashboardData } from '../dashboard.models';
import { DashboardService } from '../services/dashboard.service';
import { greeting, isNewUser, roleChips } from '../shared/dashboard-format';

@Component({
  selector: 'app-dashboard-page',
  standalone: false,
  templateUrl: './dashboard-page.component.html',
  styleUrl: './dashboard-page.component.css',
})
export class DashboardPageComponent {
  private readonly api = inject(DashboardService);

  readonly data = signal<DashboardData | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly title = computed(() => {
    const d = this.data();
    return d ? greeting(d.firstName, new Date().getHours()) : 'Pregled';
  });
  readonly today = computed(() => {
    const d = this.data();
    return d ? formatDateOnly(d.today) : '';
  });
  readonly roles = computed(() => {
    const d = this.data();
    return d ? roleChips(d) : [];
  });
  readonly isNew = computed(() => {
    const d = this.data();
    return !!d && isNewUser(d);
  });

  private readonly load$ = new Subject<void>();

  constructor() {
    // Each load cancels the previous one, so a slow answer can not overwrite a newer one.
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
                  : 'Pregled se nije mogao učitati.',
              );
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((d) => {
        this.loading.set(false);
        if (d) this.data.set(d);
      });

    this.load$.next();
  }

  retry(): void {
    this.load$.next();
  }
}