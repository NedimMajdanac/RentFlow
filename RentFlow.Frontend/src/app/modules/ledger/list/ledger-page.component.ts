import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { CurrentUserService } from '../../../core/services/current-user.service'; 
import { PURPOSE_OPTIONS } from '../../transactions/shared/transaction-labels';
import { TransactionPurpose } from '../../transactions/transaction.models';
import { ListingKind } from '../../properties/property.models';
import {
  EMPTY_FILTERS,
  LedgerEntry,
  LedgerFilters,
  LedgerKind,
  LedgerOrder,
  LedgerScope,
  LedgerStatus,
  LedgerSummary,
} from '../ledger.models';
import { LedgerService } from '../services/ledger.service';
import { LEDGER_WINDOW, countActiveFilters, exceedsWindow, rangeError, visiblePages } from '../shared/ledger-filters';
import { incomingLines, netLines, outgoingLines } from '../shared/ledger-format';
import {
  LEDGER_CONTRACT_OPTIONS,
  LEDGER_DIRECTION_OPTIONS,
  LEDGER_KIND_OPTIONS,
  LEDGER_STATUS_OPTIONS,
} from '../shared/ledger-labels';

const PAGE_SIZE = 10;

const rangeValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null =>
  rangeError(group.get('from')?.value as string, group.get('to')?.value as string) ? { range: true } : null;

@Component({
  selector: 'app-ledger-page',
  standalone: false,
  templateUrl: './ledger-page.component.html',
  styleUrls: ['../../transactions/list/transactions-page.component.css', './ledger-page.component.css'],
})
export class LedgerPageComponent {
  private readonly api = inject(LedgerService);
  private readonly route = inject(ActivatedRoute);
  private readonly currencyService = inject(CurrencyService);
  private readonly currentUser = inject(CurrentUserService);

  readonly scope: LedgerScope = this.route.snapshot.data['scope'] === 'all' ? 'all' : 'mine';
  readonly allRecords = this.scope === 'all';

  readonly isAdmin = computed(() => this.currentUser.currentUser()?.isAdmin === true);

  readonly kindOptions = LEDGER_KIND_OPTIONS;
  readonly statusOptions = LEDGER_STATUS_OPTIONS;
  readonly purposeOptions = PURPOSE_OPTIONS;
  readonly directionOptions = LEDGER_DIRECTION_OPTIONS;
  readonly contractOptions = LEDGER_CONTRACT_OPTIONS;
  readonly window = LEDGER_WINDOW;

  readonly items = signal<LedgerEntry[]>([]);
  readonly total = signal(0);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<LedgerSummary | null>(null);
  readonly currencies = signal<Currency[]>([]);

  readonly transactionId = signal<number | null>(null);
  readonly contractId = signal<number | null>(null);
  readonly detailsRefundId = signal<number | null>(null);

  readonly filters = new FormGroup(
    {
      kind: new FormControl<LedgerKind | ''>('', { nonNullable: true }),
      status: new FormControl<LedgerStatus | ''>('', { nonNullable: true }),
      purpose: new FormControl<TransactionPurpose | ''>('', { nonNullable: true }),
      direction: new FormControl<'Incoming' | 'Outgoing' | ''>('', { nonNullable: true }),
      contractType: new FormControl<ListingKind | ''>('', { nonNullable: true }),
      currencyId: new FormControl<number | null>(null),
      from: new FormControl('', { nonNullable: true }),
      to: new FormControl('', { nonNullable: true }),
      order: new FormControl<LedgerOrder>('Newest', { nonNullable: true }),
    },
    { validators: [rangeValidator] },
  );
  readonly activeFilters = signal(0);

  readonly totalPages = computed(() => visiblePages(this.total(), PAGE_SIZE));
  readonly windowExceeded = computed(() => exceedsWindow(this.total()));
  readonly showEmptyAll = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.activeFilters() === 0,
  );
  readonly showNoResults = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.activeFilters() > 0,
  );

  readonly entryCount = computed(() => {
    const s = this.summary();
    return s ? s.paymentCount + s.refundCount : null;
  });
  readonly incoming = computed(() => incomingLines(this.summary()?.totals ?? []));
  readonly outgoing = computed(() => outgoingLines(this.summary()?.totals ?? []));
  readonly net = computed(() => netLines(this.summary()?.totals ?? []));

  readonly incomingLabel = this.allRecords ? 'Ukupno uplaćeno' : 'Dolazni novac';
  readonly outgoingLabel = this.allRecords ? 'Ukupno vraćeno' : 'Odlazni novac';
  readonly incomingHint = this.allRecords ? 'Završene uplate svih korisnika' : 'Završene uplate koje ste primili i povrati koje ste dobili';
  readonly outgoingHint = this.allRecords ? 'Završeni povrati svih korisnika' : 'Završene uplate koje ste platili i povrati koje ste vratili';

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
  private readonly summary$ = new Subject<void>();

  constructor() {
    const params = this.route.snapshot.queryParamMap;
    const idOf = (key: string): number | null => {
      const n = Number(params.get(key));
      return Number.isInteger(n) && n > 0 ? n : null;
    };
    this.transactionId.set(idOf('transactionId'));
    this.contractId.set(idOf('contractId'));
    this.countFilters();

    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api
            .entries(
              { ...this.currentFilters(), order: this.filters.controls.order.value, pageNumber: this.page(), pageSize: PAGE_SIZE },
              this.scope,
            )
            .pipe(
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

        const last = visiblePages(res.totalCount, PAGE_SIZE);
        if (res.items.length === 0 && this.page() > 1) {
          this.page.set(Math.min(this.page() - 1, last));
          this.reload$.next();
          return;
        }

        this.items.set(res.items);
        this.total.set(res.totalCount);
      });

    this.summary$
      .pipe(
        switchMap(() => this.api.summary(this.currentFilters(), this.scope).pipe(catchError(() => of(null)))),
        takeUntilDestroyed(),
      )
      .subscribe((s) => {
        if (s) this.summary.set(s); // the counters are an extra; a failed refresh keeps the old numbers
      });

    this.filters.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.countFilters());
    this.filters.valueChanges.pipe(debounceTime(300), takeUntilDestroyed()).subscribe(() => {
      if (this.filters.invalid) return; // an invalid period is explained under the fields, no request is sent
      this.page.set(1);
      this.refresh();
    });

    this.currencyService.getAll().subscribe({
      next: (list) => this.currencies.set(list),
      error: () => {}, // the currency filter is an extra; the view works without it
    });

    this.refresh();
  }

  refresh(): void {
    this.reload$.next();
    this.summary$.next();
  }

  retry(): void {
    this.refresh();
  }

  private currentFilters(): LedgerFilters {
    const f = this.filters.getRawValue();
    return {
      kind: f.kind,
      status: f.status,
      purpose: f.purpose,
      direction: this.allRecords ? '' : f.direction,
      contractType: f.contractType,
      currencyId: f.currencyId,
      transactionId: this.transactionId(),
      contractId: this.contractId(),
      from: f.from,
      to: f.to,
    };
  }

  private countFilters(): void {
    this.activeFilters.set(countActiveFilters(this.currentFilters()));
  }

  clearFilters(): void {
    this.filters.reset(
      { kind: '', status: '', purpose: '', direction: '', contractType: '', currencyId: null, from: '', to: '', order: 'Newest' },
      { emitEvent: false },
    );
    this.transactionId.set(null);
    this.contractId.set(null);
    this.countFilters();
    this.page.set(1);
    this.refresh();
  }

  showPending(): void {
    this.filters.patchValue({ status: 'Pending' });
  }

  focusTransaction(id: number): void {
    this.filters.reset(
      { kind: '', status: '', purpose: '', direction: '', contractType: '', currencyId: null, from: '', to: '', order: 'Oldest' },
      { emitEvent: false },
    );
    this.contractId.set(null);
    this.transactionId.set(id);
    this.countFilters();
    this.page.set(1);
    this.refresh();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  clearTransaction(): void {
    this.transactionId.set(null);
    this.filters.patchValue({ order: 'Newest' }, { emitEvent: false });
    this.countFilters();
    this.page.set(1);
    this.refresh();
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  private errorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    if (err.status === 403 || err.status === 404) return 'Nemate pravo da vidite ovaj pregled.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Zapisi se nisu mogli učitati.';
  }

  get rangeInvalid(): boolean {
    return !!this.filters.errors?.['range'];
  }
}