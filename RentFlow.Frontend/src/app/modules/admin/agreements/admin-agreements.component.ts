import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { Subject, catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { buildPageItems } from '../../../core/utils/pager';
import { ContractStatus } from '../../contracts/contract.models';
import { AdminAgreement } from '../admin.models';
import { AdminAgreementService } from '../services/admin-agreement.service';
import { listErrorMessage } from '../shared/admin-errors';
import { agreementDateLines, priceText, relatedText } from '../shared/admin-format';
import { AGREEMENT_STATUS_PILLS, LISTING_KIND_LABELS, PARTY_LABELS, agreementStatusLabel } from '../shared/admin-labels';
import { focusLabel, parseContractId } from '../shared/admin-links';
import { createPeriodForm, isPeriodSet } from '../shared/admin-period';
import { formatMoney } from '../../../core/utils/money';

const PAGE_SIZE = 10;


@Component({
  selector: 'app-admin-agreements',
  standalone: false,
  templateUrl: './admin-agreements.component.html',
  styleUrls: ['../users/admin-users.component.css', '../shared/admin-lists.css'],
})
export class AdminAgreementsComponent {
  private readonly api = inject(AdminAgreementService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  readonly pills = AGREEMENT_STATUS_PILLS;

  readonly items = signal<AdminAgreement[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly status = signal<ContractStatus | ''>('');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly period = createPeriodForm();
  readonly periodSet = signal(false);

  readonly contractId = signal<number | null>(null);

  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly filtersSet = computed(() => this.status() !== '' || this.periodSet());
  readonly filtered = computed(() => this.filtersSet() || this.contractId() !== null);
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);
  readonly focusText = computed(() => {
    const id = this.contractId();
    return id === null ? '' : focusLabel(this.items().find((a) => a.id === id)?.documentNumber, id);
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
          this.api
            .list({ status: this.status(), ...this.period.getRawValue(), contractId: this.contractId() }, this.page(), PAGE_SIZE)
            .pipe(
              catchError((err: HttpErrorResponse) => {
                this.error.set(listErrorMessage(err, 'Ugovori se nisu mogli učitati.'));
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
        tap((v) => this.periodSet.set(isPeriodSet(v))),
        debounceTime(300),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        if (this.period.invalid) return;
        this.page.set(1);
        this.reload$.next();
      });

    this.route.queryParamMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.contractId.set(parseContractId(params.get('contractId')));
      this.page.set(1);
      this.reload$.next();
    });
  }

  retry(): void {
    this.reload$.next();
  }

  setStatus(status: ContractStatus | ''): void {
    if (status === this.status()) return;
    this.status.set(status);
    this.page.set(1);
    this.reload$.next();
  }

  clearFilters(): void {
    this.resetFilters();
    this.page.set(1);
    this.reload$.next();
  }

  showAll(): void {
    if (this.contractId() === null) return;
    void this.router.navigate([], { relativeTo: this.route, queryParams: { contractId: null }, queryParamsHandling: 'merge' });
  }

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

  kindLabel(a: AdminAgreement): string {
    return LISTING_KIND_LABELS[a.contractType];
  }

  statusLabel(a: AdminAgreement): string {
    return agreementStatusLabel(a.contractType, a.status);
  }

  parties(a: AdminAgreement): { first: string; second: string } {
    return PARTY_LABELS[a.contractType];
  }

  dates(a: AdminAgreement): string[] {
    return agreementDateLines(a);
  }

  amount(a: AdminAgreement): string {
    return priceText(a.amount, a.currencyCode, a.contractType);
  }

  deposit(a: AdminAgreement): string {
    return a.deposit ? formatMoney(a.deposit, a.currencyCode) : '';
  }

  related(a: AdminAgreement): string {
    return relatedText(a.paymentCount, a.refundCount);
  }

  hasRelated(a: AdminAgreement): boolean {
    return a.paymentCount + a.refundCount > 0;
  }

  created(a: AdminAgreement): string {
    return formatTimestamp(a.createdAtUtc);
  }
}