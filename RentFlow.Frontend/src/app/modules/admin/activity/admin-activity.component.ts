import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { buildPageItems } from '../../../core/utils/pager';
import { ActivityFilters, ActivityItem, ActivityTypeOption, ActivityUser } from '../admin.models';
import { AdminActivityService } from '../services/admin-activity.service';
import { countActiveFilters } from '../shared/activity-filters';
import { groupTypes, toRows } from '../shared/activity-format';
import { listErrorMessage } from '../shared/admin-errors';
import { createPeriodForm, isPeriodSet } from '../shared/admin-period';

const PAGE_SIZE = 10;


@Component({
  selector: 'app-admin-activity',
  standalone: false,
  templateUrl: './admin-activity.component.html',
  styleUrls: ['../users/admin-users.component.css', '../shared/admin-lists.css', './admin-activity.component.css'],
})
export class AdminActivityComponent {
  private readonly api = inject(AdminActivityService);

  readonly items = signal<ActivityItem[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly user = signal<ActivityUser | null>(null);
  readonly type = signal('');
  readonly period = createPeriodForm();
  private readonly periodValue = signal({ from: '', to: '' });

  readonly types = signal<ActivityTypeOption[]>([]);
  readonly typesFailed = signal(false);
  readonly typeGroups = computed(() => groupTypes(this.types()));

  readonly filters = computed<ActivityFilters>(() => ({
    userId: this.user()?.id ?? null,
    type: this.type(),
    from: this.periodValue().from,
    to: this.periodValue().to,
  }));
  readonly filterCount = computed(() => countActiveFilters(this.filters()));

  readonly rows = computed(() => toRows(this.items(), this.user()?.id ?? null));
  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);
  readonly liveText = computed(() =>
    this.loading() || this.error() ? '' : `Prikazano ${this.items().length} od ${this.total()} zapisa.`,
  );

  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api.list(this.filters(), this.page(), PAGE_SIZE).pipe(
            catchError((err: HttpErrorResponse) => {
              this.error.set(listErrorMessage(err, 'Aktivnost se nije mogla učitati.'));
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.loading.set(false);
        if (!res) return;

        if (res.items.length === 0 && this.page() > 1) {
          this.page.set(Math.max(1, res.totalPages));
          this.reload$.next();
          return;
        }

        this.items.set(res.items);
        this.total.set(res.totalCount);
        this.totalPages.set(Math.max(1, res.totalPages));
      });

    this.period.valueChanges
      .pipe(
        tap(() => this.periodValue.set(this.period.getRawValue())),
        debounceTime(300),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        if (this.period.invalid) return;
        this.page.set(1);
        this.reload$.next();
      });

    this.loadTypes();
    this.reload$.next();
  }

  loadTypes(): void {
    this.typesFailed.set(false);
    this.api.types().subscribe({
      next: (list) => this.types.set(list),
      error: () => this.typesFailed.set(true), 
    });
  }

  retry(): void {
    this.reload$.next();
  }

  onType(event: Event): void {
    const value = (event.target as HTMLSelectElement).value;
    if (value === this.type()) return;

    this.type.set(value);
    this.page.set(1);
    this.reload$.next();
  }

  pickUser(user: ActivityUser | null): void {
    this.user.set(user);
    this.page.set(1);
    this.reload$.next();
  }

  filterByUser(item: ActivityItem): void {
    this.pickUser({ id: item.userId, fullName: item.userName, email: null });
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  clearFilters(): void {
    this.user.set(null);
    this.type.set('');
    this.period.reset({ from: '', to: '' }, { emitEvent: false });
    this.periodValue.set({ from: '', to: '' });
    this.page.set(1);
    this.reload$.next();
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  get rangeInvalid(): boolean {
    return !!this.period.errors?.['range'];
  }

  get periodSet(): boolean {
    return isPeriodSet(this.periodValue());
  }

  time(a: ActivityItem): string {
    return formatTimestamp(a.occurredAtUtc);
  }
}