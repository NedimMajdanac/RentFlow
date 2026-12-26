import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { formatDateOnly, plural } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { RecordPaymentDialogComponent } from '../record/record-payment-dialog.component';
import { ResolveTransactionDialogComponent } from '../resolve/resolve-transaction-dialog.component';
import { TransactionService } from '../services/transaction.service';
import { availablePurposes } from '../shared/payment-limits';
import { TransactionCardComponent } from '../shared/transaction-card.component';
import { INSTALLMENT_LABELS } from '../shared/transaction-labels';
import {
  ContractPayments,
  Installment,
  RecordTransactionResult,
  ResolveRequest,
  ResolveResult,
} from '../transaction.models';
import { RecordRefundDialogComponent } from '../../refunds/record/record-refund-dialog.component';
import { ResolveRefundDialogComponent } from '../../refunds/resolve/resolve-refund-dialog.component';
import { RecordRefundResult, RefundDecisionRequest, ResolveRefundResult } from '../../refunds/refund.models';
import { refundedOnContract } from '../../refunds/shared/refund-math';
import { nestedRefundLines, resolvedMessage, savedMessage } from '../../refunds/shared/refund-lines';
import { TransactionItem, ChangeCurrencyResult } from '../transaction.models'; 
import { ChangeCurrencyDialogComponent } from '../change-currency/change-currency-dialog.component';


@Component({
  selector: 'app-contract-payments',
  standalone: true,
  imports: [TransactionCardComponent, RecordPaymentDialogComponent, ResolveTransactionDialogComponent, RecordRefundDialogComponent, ResolveRefundDialogComponent, ChangeCurrencyDialogComponent],
  templateUrl: './contract-payments.component.html',
  styleUrl: './contract-payments.component.css',
})
export class ContractPaymentsComponent implements OnInit {
  private readonly api = inject(TransactionService);

  readonly kind = input.required<'rent' | 'sale'>();
  readonly contractId = input.required<number>();
  readonly deposit = input<number | null>(null);

  readonly loaded = output<ContractPayments>();

  readonly data = signal<ContractPayments | null>(null);
  readonly loading = signal(true);
  readonly error = signal<'notFound' | 'failed' | null>(null);

  readonly recordOpen = signal<{ installmentId: number | null } | null>(null);
  readonly resolveTarget = signal<ResolveRequest | null>(null);
  readonly toast = signal<{ text: string; kind: 'success' | 'error' } | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  readonly purposes = computed(() => {
    const d = this.data();
    return d ? availablePurposes(d, this.deposit()) : [];
  });
  readonly canRecord = computed(() => this.purposes().length > 0);
  readonly canRecordRent = computed(() => this.purposes().includes('Rent'));

  readonly awaitingMyDecision = computed(() => this.data()?.transactions.filter((t) => t.canResolve).length ?? 0);
  readonly announcedByMe = computed(() => {
    const d = this.data();
    return d?.isPayer ? d.transactions.filter((t) => t.status === 'Pending').length : 0;
  });

  readonly progress = computed(() => {
    const s = this.data()?.summary;
    return s && s.agreed > 0 ? Math.min(100, Math.round((s.paid / s.agreed) * 100)) : 0;
  });

  readonly refundTarget = signal<TransactionItem | null>(null);
readonly refundDecision = signal<RefundDecisionRequest | null>(null);

readonly refundedTotal = computed(() => refundedOnContract(this.data()?.transactions ?? []));

readonly refundsAwaitingMe = computed(
  () => this.data()?.transactions.reduce((n, t) => n + t.refunds.filter((r) => r.canResolve).length, 0) ?? 0,
  );
  readonly changeTarget = signal<TransactionItem | null>(null);

  onCurrencyChanged(res: ChangeCurrencyResult): void {
    this.changeTarget.set(null);
    this.reload(); 
    this.showToast(`Valuta uplate je promijenjena: ${formatMoney(res.paidAmount, res.currencyCode)}.`);
  }

refundLines(d: RefundDecisionRequest): string[] {
  return nestedRefundLines(d);
}

onRefunded(res: RecordRefundResult): void {
  this.refundTarget.set(null);
  this.reload(); 
  this.showToast(savedMessage(res));
}

onRefundResolved(res: ResolveRefundResult): void {
  this.refundDecision.set(null);
  this.reload();
  this.showToast(resolvedMessage(res));
}

  private readonly load$ = new Subject<boolean>();

  constructor() {
    this.load$
      .pipe(
        tap((silent) => {
          if (!silent) {
            this.loading.set(true);
            this.error.set(null);
          }
        }),
        switchMap((silent) =>
          this.api.forContract(this.contractId()).pipe(
            catchError((err: HttpErrorResponse) => {
              if (!silent || !this.data()) this.error.set(err.status === 404 ? 'notFound' : 'failed');
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((d) => {
        this.loading.set(false);
        if (!d) return;
        this.error.set(null);
        this.data.set(d);
        this.loaded.emit(d);
      });
  }

  ngOnInit(): void {
    this.load$.next(false);
  }

  retry(): void {
    this.load$.next(false);
  }

  reload(): void {
    this.load$.next(true);
  }

  openRecord(installmentId: number | null): void {
    this.recordOpen.set({ installmentId });
  }

  onSaved(res: RecordTransactionResult): void {
    this.recordOpen.set(null);
    this.reload();
    this.showToast(
      res.alreadyRecorded
        ? 'Uplata je već bila evidentirana.'
        : res.status === 'Pending'
          ? 'Uplata je prijavljena i čeka potvrdu primaoca.'
          : 'Uplata je evidentirana.',
    );
  }

  onResolved(res: ResolveResult): void {
    this.resolveTarget.set(null);
    this.reload();
    this.showToast(res.status === 'Completed' ? 'Uplata je potvrđena.' : 'Uplata je odbijena.');
  }

  private showToast(text: string, kind: 'success' | 'error' = 'success'): void {
    clearTimeout(this.toastTimer);
    this.toast.set({ text, kind });
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  money(amount: number): string {
    return formatMoney(amount, this.data()?.currencyCode ?? '');
  }

  date(value: string): string {
    return formatDateOnly(value);
  }

  installmentLabel(i: Installment): string {
    return INSTALLMENT_LABELS[i.status];
  }

  installmentsWord(count: number): string {
    return plural(count, 'rata', 'rate', 'rata');
  }
}