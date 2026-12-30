import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { buildPageItems } from '../../../core/utils/pager';
import { EMPTY_FILTERS, LedgerEntry, LedgerStatus } from '../../ledger/ledger.models';
import { LedgerService } from '../../ledger/services/ledger.service';
import { LEDGER_WINDOW, exceedsWindow, visiblePages } from '../../ledger/shared/ledger-filters';
import { conversionLine, peopleLine } from '../../ledger/shared/ledger-format';
import { KIND_LABELS, LEDGER_STATUS_OPTIONS, STATUS_LABELS } from '../../ledger/shared/ledger-labels';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { listErrorMessage } from '../shared/admin-errors';
import { focusLabel, parseContractId } from '../shared/admin-links';
import { createPeriodForm, isPeriodSet } from '../shared/admin-period';

const PAGE_SIZE = 10;

/**
 * Payments and refunds of everybody, with a status filter, a period and a link to the agreement each belongs to.
 * View only; the data comes from the admin scope of the transactions view. Declared in AdminModule.
 */
@Component({
  selector: 'app-admin-transactions',
  standalone: false,
  templateUrl: './admin-transactions.component.html',
  styleUrls: ['../users/admin-users.component.css', '../shared/admin-lists.css'],
})
export class AdminTransactionsComponent {
  private readonly api = inject(LedgerService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly pills = LEDGER_STATUS_OPTIONS;
  readonly window = LEDGER_WINDOW;

  readonly items = signal<LedgerEntry[]>([]);
  readonly total = signal(0);
  readonly page = signal(1);
  readonly status = signal<LedgerStatus | ''>('');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly period = createPeriodForm();
  readonly periodSet = signal(false);

  /** Set from the address ("?contractId=7"): only the records of this agreement are shown. */
  readonly contractId = signal<number | null>(null);

  // the server builds a page from the first N entries of each source, so the view has a window
  readonly totalPages = computed(() => visiblePages(this.total(), PAGE_SIZE));
  readonly windowExceeded = computed(() => exceedsWindow(this.total()));
  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly filtersSet = computed(() => this.status() !== '' || this.periodSet());
  readonly filtered = computed(() => this.filtersSet() || this.contractId() !== null);
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);
  readonly focusText = computed(() => {
    const id = this.contractId();
    return id === null ? '' : focusLabel(this.items().find((e) => e.contractId === id)?.documentNumber, id);
  });

  private readonly reload$ = new Subject<void>();

  constructor() {
    // Each new request cancels the previous one, so a slow answer can never overwrite a newer one.
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() => {
          const { from, to } = this.period.getRawValue();
          return this.api
            .entries(
              { ...EMPTY_FILTERS, status: this.status(), from, to, contractId: this.contractId(), order: 'Newest', pageNumber: this.page(), pageSize: PAGE_SIZE },
              'all',
            )
            .pipe(
              catchError((err: HttpErrorResponse) => {
                this.error.set(listErrorMessage(err, 'Transakcije se nisu mogle učitati.'));
                return of(null);
              }),
            );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.loading.set(false);
        if (!res) return;

        // The page we were on no longer exists: go to the last existing one.
        if (res.items.length === 0 && this.page() > 1) {
          this.page.set(Math.min(this.page() - 1, visiblePages(res.totalCount, PAGE_SIZE)));
          this.reload$.next();
          return;
        }

        this.items.set(res.items);
        this.total.set(res.totalCount);
      });

    // the request waits for a pause in changing the dates; an invalid period is explained under the fields and not sent
    this.period.valueChanges
      .pipe(
        tap((v) => this.periodSet.set(isPeriodSet(v))),
        debounceTime(300),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        if (this.period.invalid) return;
        this.page.set(1);
        this.reload$.next();
      });

    // The first load and every later change of the address ("?contractId=") come through here.
    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.contractId.set(parseContractId(params.get('contractId')));
      this.page.set(1);
      this.reload$.next();
    });
  }

  retry(): void {
    this.reload$.next();
  }

  setStatus(status: LedgerStatus | ''): void {
    if (status === this.status()) return;
    this.status.set(status);
    this.page.set(1);
    this.reload$.next();
  }

  /** Clears the status and the period. */
  clearFilters(): void {
    this.resetFilters();
    this.page.set(1);
    this.reload$.next();
  }

  /** Leaves the view of one agreement: the address loses "contractId", and that reloads the list. */
  showAll(): void {
    if (this.contractId() === null) return;
    void this.router.navigate([], { relativeTo: this.route, queryParams: { contractId: null }, queryParamsHandling: 'merge' });
  }

  /** The button of the empty result: clears everything, including the one-agreement view. */
  clearAll(): void {
    if (this.contractId() === null) return this.clearFilters();
    this.resetFilters();
    this.showAll();
  }

  private resetFilters(): void {
    this.status.set('');
    this.period.reset({ from: '', to: '' }, { emitEvent: false });
    this.periodSet.set(false);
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

  // ---------- display helpers ----------
  kindLabel(e: LedgerEntry): string {
    return KIND_LABELS[e.kind];
  }

  purpose(e: LedgerEntry): string {
    return PURPOSE_LABELS[e.purpose];
  }

  statusLabel(e: LedgerEntry): string {
    return STATUS_LABELS[e.status];
  }

  people(e: LedgerEntry): string {
    return peopleLine(e);
  }

  amount(e: LedgerEntry): string {
    return formatMoney(e.amount, e.currencyCode);
  }

  conversion(e: LedgerEntry): string | null {
    return conversionLine(e);
  }

  /** A refund names the payment it returns. */
  original(e: LedgerEntry): string | null {
    return e.original ? `Povrat uplate #${e.original.transactionId}` : null;
  }

  date(e: LedgerEntry): string {
    return formatDateOnly(e.date);
  }
}