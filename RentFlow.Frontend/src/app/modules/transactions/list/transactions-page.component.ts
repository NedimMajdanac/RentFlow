import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatMoney } from '../../../core/utils/money';
import { ResolveTransactionDialogComponent } from '../resolve/resolve-transaction-dialog.component';
import { TransactionService } from '../services/transaction.service';
import { TransactionCardComponent } from '../shared/transaction-card.component';
import { PURPOSE_OPTIONS, STATUS_OPTIONS } from '../shared/transaction-labels';
import {
  CurrencyTotal,
  ResolveRequest,
  ResolveResult,
  TransactionItem,
  TransactionPurpose,
  TransactionRole,
  TransactionStatus,
  TransactionSummary,
  ChangeCurrencyResult 
} from '../transaction.models';
import { RecordRefundDialogComponent } from '../../refunds/record/record-refund-dialog.component';
import { ResolveRefundDialogComponent } from '../../refunds/resolve/resolve-refund-dialog.component';
import { RecordRefundResult, RefundDecisionRequest, ResolveRefundResult } from '../../refunds/refund.models';
import { nestedRefundLines, resolvedMessage, savedMessage } from '../../refunds/shared/refund-lines';
import { TransactionsSwitchComponent } from '../shared/transactions-switch.component';
import { ChangeCurrencyDialogComponent } from '../change-currency/change-currency-dialog.component';


const PAGE_SIZE = 10;

const rangeValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const from = group.get('from')?.value as string;
  const to = group.get('to')?.value as string;
  return from && to && to < from ? { range: true } : null;
};

@Component({
  selector: 'app-transactions-page',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, TransactionCardComponent, ResolveTransactionDialogComponent,TransactionsSwitchComponent, RecordRefundDialogComponent, ResolveRefundDialogComponent, ChangeCurrencyDialogComponent],
  templateUrl: './transactions-page.component.html',
  styleUrl: './transactions-page.component.css',
})
export class TransactionsPageComponent {
  private readonly api = inject(TransactionService);

  readonly statusOptions = STATUS_OPTIONS;
  readonly purposeOptions = PURPOSE_OPTIONS;

  readonly items = signal<TransactionItem[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<TransactionSummary | null>(null);

  readonly resolveTarget = signal<ResolveRequest | null>(null);
  readonly toast = signal<{ text: string; kind: 'success' | 'error' } | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  readonly filters = new FormGroup(
    {
      status: new FormControl<TransactionStatus | ''>('', { nonNullable: true }),
      purpose: new FormControl<TransactionPurpose | ''>('', { nonNullable: true }),
      role: new FormControl<TransactionRole>('Any', { nonNullable: true }),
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

  readonly refundTarget = signal<TransactionItem | null>(null);
  readonly refundDecision = signal<RefundDecisionRequest | null>(null);

  readonly changeTarget = signal<TransactionItem | null>(null);

  onCurrencyChanged(res: ChangeCurrencyResult): void {
    this.changeTarget.set(null);
    this.reload$.next();
    this.loadSummary();
    this.showToast(`Valuta uplate je promijenjena: ${formatMoney(res.paidAmount, res.currencyCode)}.`);
  }

  refundLines(d: RefundDecisionRequest): string[] {
    return nestedRefundLines(d);
  }

  onRefunded(res: RecordRefundResult): void {
    this.refundTarget.set(null);
    this.reload$.next();
    this.loadSummary();
    this.showToast(savedMessage(res));
  }

  onRefundResolved(res: ResolveRefundResult): void {
    this.refundDecision.set(null);
    this.reload$.next();
    this.loadSummary();
    this.showToast(resolvedMessage(res));
  }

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
    this.activeFilters.set(
      (f.status ? 1 : 0) + (f.purpose ? 1 : 0) + (f.role !== 'Any' ? 1 : 0) + (f.from ? 1 : 0) + (f.to ? 1 : 0),
    );
  }

  clearFilters(): void {
    this.filters.reset({ status: '', purpose: '', role: 'Any', from: '', to: '' });
  }

  showAwaitingMyDecision(): void {
    this.filters.reset({ status: 'Pending', purpose: '', role: 'Received', from: '', to: '' });
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  onResolved(res: ResolveResult): void {
    this.resolveTarget.set(null);
    this.reload$.next();
    this.loadSummary();
    this.showToast(res.status === 'Completed' ? 'Uplata je potvrđena.' : 'Uplata je odbijena.');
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
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Transakcije se nisu mogle učitati.';
  }

  totals(list: CurrencyTotal[] | undefined): string[] {
    return (list ?? []).map((t) => formatMoney(t.amount, t.currencyCode));
  }

  get rangeInvalid(): boolean {
    return !!this.filters.errors?.['range'];
  }
}