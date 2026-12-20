import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatMoney } from '../../../core/utils/money';
import { TransactionsSwitchComponent } from '../../transactions/shared/transactions-switch.component';
import { CurrencyTotal } from '../../transactions/transaction.models';
import { ResolveRefundDialogComponent } from '../resolve/resolve-refund-dialog.component';
import { RefundDetailsDialogComponent } from '../details/refund-details-dialog.component';
import { RefundItem, RefundListDecision, RefundRole, RefundStatus, RefundSummary, ResolveRefundResult } from '../refund.models';
import { RefundService } from '../services/refund.service';
import { REFUND_STATUS_OPTIONS } from '../shared/refund-labels';
import { listRefundLines, resolvedMessage } from '../shared/refund-lines';
import { RefundCardComponent } from '../shared/refund-card.component';

const PAGE_SIZE = 10;

const rangeValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const from = group.get('from')?.value as string;
  const to = group.get('to')?.value as string;
  return from && to && to < from ? { range: true } : null;
};

@Component({
  selector: 'app-refunds-page',
  standalone: true,
  imports: [
    ReactiveFormsModule, RouterLink, TransactionsSwitchComponent, RefundCardComponent,
    ResolveRefundDialogComponent, RefundDetailsDialogComponent,
  ],
  templateUrl: './refunds-page.component.html',
  styleUrl: '../../transactions/list/transactions-page.component.css',
})
export class RefundsPageComponent {
  private readonly api = inject(RefundService);

  readonly statusOptions = REFUND_STATUS_OPTIONS;

  readonly items = signal<RefundItem[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<RefundSummary | null>(null);

  readonly resolveTarget = signal<RefundListDecision | null>(null);
  readonly detailsId = signal<number | null>(null);
  readonly toast = signal<{ text: string; kind: 'success' | 'error' } | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  readonly filters = new FormGroup(
    {
      status: new FormControl<RefundStatus | ''>('', { nonNullable: true }),
      role: new FormControl<RefundRole>('Any', { nonNullable: true }),
      from: new FormControl('', { nonNullable: true }),
      to: new FormControl('', { nonNullable: true }),
    },
    { validators: [rangeValidator] },
  );
  readonly activeFilters = signal(0);

  readonly showEmptyAll = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.activeFilters() === 0,
  );
  readonly showNoResults = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.activeFilters() > 0,
  );

  readonly pageItems = computed<(number | '…')[]>(() => {
    const total = this.totalPages();
    const current = this.page();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);

    const items: (number | '…')[] = [1];
    const start = Math.max(2, current - 1);
    const end = Math.min(total - 1, current + 1);
    if (start > 2) items.push('…');
    for (let i = start; i <= end; i++) items.push(i);
    if (end < total - 1) items.push('…');
    items.push(total);
    return items;
  });

  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api.mine({ ...this.filters.getRawValue(), pageNumber: this.page(), pageSize: PAGE_SIZE }).pipe(
            catchError((err: HttpErrorResponse) => {
              this.error.set(this.errorMessage(err));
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

    this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.countFilters());
    this.filters.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => {
      if (this.filters.invalid) return; 
      this.page.set(1);
      this.reload$.next();
    });

    this.reload$.next();
    this.loadSummary();
  }

  retry(): void {
    this.reload$.next();
    this.loadSummary();
  }

  private loadSummary(): void {
    this.api.summary().subscribe({
      next: (s) => this.summary.set(s),
      error: () => {}, 
    });
  }

  private countFilters(): void {
    const f = this.filters.getRawValue();
    this.activeFilters.set((f.status ? 1 : 0) + (f.role !== 'Any' ? 1 : 0) + (f.from ? 1 : 0) + (f.to ? 1 : 0));
  }

  clearFilters(): void {
    this.filters.reset({ status: '', role: 'Any', from: '', to: '' });
  }

  showPending(): void {
    this.filters.reset({ status: 'Pending', role: 'Any', from: '', to: '' });
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  refundLines(d: RefundListDecision): string[] {
    return listRefundLines(d.item);
  }

  onResolved(res: ResolveRefundResult): void {
    this.resolveTarget.set(null);
    this.reload$.next();
    this.loadSummary();
    this.showToast(resolvedMessage(res));
  }

  onStale(): void {
    this.reload$.next();
    this.loadSummary();
  }

  private showToast(text: string): void {
    clearTimeout(this.toastTimer);
    this.toast.set({ text, kind: 'success' });
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  private errorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Povrati se nisu mogli učitati.';
  }

  totals(list: CurrencyTotal[] | undefined): string[] {
    return (list ?? []).map((t) => formatMoney(t.amount, t.currencyCode));
  }

  get rangeInvalid(): boolean {
    return !!this.filters.errors?.['range'];
  }
}