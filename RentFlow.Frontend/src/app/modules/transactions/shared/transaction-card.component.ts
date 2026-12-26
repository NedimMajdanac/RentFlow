import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { RefundDecisionRequest } from '../../refunds/refund.models';
import { REFUND_STATE_LABELS, REFUND_STATUS_LABELS } from '../../refunds/shared/refund-labels';
import { refundState, refundedAmount } from '../../refunds/shared/refund-math';
import { RefundStatus, ResolveRequest, TransactionItem, TransactionRefund } from '../transaction.models';
import { METHOD_LABELS, PURPOSE_LABELS, STATUS_LABELS } from './transaction-labels';
import { changeLine } from '../shared/currency-change';
import { CurrencyChange } from '../transaction.models'; 

@Component({
  selector: 'app-transaction-card',
  standalone: true,
  imports: [RouterLink],
  template: `
    <article class="tx" [class.tx--pending]="item().status === 'Pending'">
      <div class="tx__main">
        <div class="tx__titlerow">
          <strong class="tx__title">{{ purposeLabel() }}</strong>
          @if (item().installmentDueDate; as due) { <span class="tx__sub">rata {{ date(due) }}</span> }
          <span [class]="'chip chip--' + item().status">{{ statusLabel() }}</span>
          @if (item().currencyChanges.length) {
            <ul class="changes" aria-label="Historija promjena valute">
              @for (c of item().currencyChanges; track c.id) {
                <li>
                  <b>Valuta promijenjena:</b> {{ changeText(c) }}
                  <small>· {{ c.changedByName }}, {{ stamp(c.changedAtUtc) }}@if (c.note) { · {{ c.note }} }</small>
                </li>
              }
            </ul>
          }
          @if (state() !== 'none') { <span [class]="'chip chip--r-' + state()">{{ stateLabel() }}</span> }
        </div>

        @if (showContract()) {
          <a class="tx__contract" [routerLink]="contractLink()">{{ item().propertyTitle }}</a>
          <small class="tx__people">{{ item().documentNumber }} · {{ item().payerName }} → {{ item().receiverName }}</small>
        }

        <dl class="meta">
          <div><dt>Datum uplate</dt><dd>{{ date(item().paymentDate) }}</dd></div>
          <div><dt>Način</dt><dd>{{ methodLabel() }}</dd></div>
          <div><dt>Evidentirao</dt><dd>{{ item().recordedByName }}</dd></div>
          @if (item().resolvedByName; as who) {
            <div>
              <dt>{{ item().status === 'Failed' ? 'Odbio' : 'Potvrdio' }}</dt>
              <dd>{{ who }}@if (confirmedOn(); as on) {, {{ on }}}</dd>
            </div>
          }
        </dl>

        @if (item().note) { <p class="note"><b>Napomena:</b> {{ item().note }}</p> }
        @if (item().resolutionNote) { <p class="note note--reply"><b>Odgovor primaoca:</b> {{ item().resolutionNote }}</p> }

        <!-- refunds of this payment: the payment stays, the refunds are added under it -->
        @if (state() !== 'none') {
          <p class="refund-sum">
            Vraćeno: <b>{{ money(refunded(), item().paidCurrencyCode) }}</b> od {{ money(item().paidAmount, item().paidCurrencyCode) }}
          </p>
        }
        @for (r of item().refunds; track r.id) {
          <div class="refund" [class.refund--failed]="r.status === 'Failed'">
            <div class="refund__main">
              <p class="refund__title">
                <b>Povrat {{ money(r.amount, r.currencyCode) }}</b>
                <span [class]="'chip chip--' + r.status">{{ refundStatusLabel(r.status) }}</span>
              </p>
              @if (r.currencyCode !== item().paidCurrencyCode) {
                <small>Iz uplate: {{ money(r.transactionAmount, item().paidCurrencyCode) }}</small>
              }
              <small>{{ date(r.refundDate) }} · {{ r.reason || 'bez razloga' }}</small>
              @if (r.resolutionNote) { <small>Napomena: {{ r.resolutionNote }}</small> }
            </div>
            @if (r.canResolve) {
              <div class="refund__actions">
                <button type="button" class="btn btn--sm" (click)="decide(r, 'confirm')">Potvrdi povrat</button>
                <button type="button" class="btn btn--sm btn--danger-light" (click)="decide(r, 'fail')">Odbij</button>
              </div>
            }
          </div>
        }
      </div>

      <div class="tx__side">
        @if (item().canResolve || item().canRefund || item().canChangeCurrency) {
          <div class="actions">
            @if (item().canResolve) {
              <button type="button" class="btn btn--sm" (click)="resolve.emit({ item: item(), action: 'confirm' })">Potvrdi uplatu</button>
              <button type="button" class="btn btn--sm btn--danger-light" (click)="resolve.emit({ item: item(), action: 'fail' })">Odbij</button>
            }
            @if (item().canChangeCurrency) {
              <button type="button" class="btn btn--sm btn--light" (click)="changeCurrency.emit(item())">Promijeni valutu</button>
            }
            @if (item().canRefund) {
              <button type="button" class="btn btn--sm btn--light" (click)="refund.emit(item())">Vrati novac</button>
            }
          </div>
        }
      </div>
    </article>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    dl, p { margin: 0; }
    .tx { display: grid; grid-template-columns: minmax(0, 1fr) 220px; gap: 20px; padding: 16px 18px; border: 1px solid #e3e8f3; border-radius: 14px; background: #fff; }
    .tx--pending { border-color: #f3d58f; box-shadow: 0 0 0 1px #f3d58f; }
    .tx__main { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
    .tx__titlerow { display: flex; align-items: center; flex-wrap: wrap; gap: 10px; }
    .tx__title { font-size: 17px; }
    .tx__sub { color: #5d6b8a; font-size: 14px; }
    .tx__contract { color: #14213d; font-size: 15px; font-weight: 700; text-decoration: none; overflow-wrap: anywhere; }
    .tx__contract:hover { color: #2158d8; text-decoration: underline; }
    .tx__people { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }
    .meta { display: flex; flex-wrap: wrap; gap: 4px 24px; margin-top: 4px; }
    .meta div { display: flex; gap: 8px; font-size: 14px; }
    .meta dt { color: #5d6b8a; }
    .meta dd { margin: 0; font-weight: 600; overflow-wrap: anywhere; }
    .note { margin-top: 4px; padding: 9px 12px; border-radius: 10px; background: #f6f8fd; font-size: 14px; line-height: 1.5; overflow-wrap: anywhere; }
    .note--reply { background: #eef3fe; color: #1b47b0; }

    .refund-sum { margin-top: 6px; font-size: 14px; color: #5d6b8a; }
    .refund-sum b { color: #14213d; }
    .refund { display: flex; align-items: flex-start; justify-content: space-between; gap: 12px; padding: 10px 12px; border: 1px solid #e3e8f3; border-radius: 10px; background: #f9fafe; }
    .refund--failed { opacity: .75; }
    .refund__main { display: flex; flex-direction: column; gap: 3px; min-width: 0; }
    .refund__title { display: flex; align-items: center; flex-wrap: wrap; gap: 8px; font-size: 14px; }
    .refund__main small { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }
    .refund__actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; }

    .tx__side { display: flex; flex-direction: column; align-items: flex-end; gap: 4px; text-align: right; }
    .tx__side small { color: #5d6b8a; font-size: 13px; }
    .amount { font-size: 20px; font-weight: 800; white-space: nowrap; }
    .amount--failed { color: #8a97b3; text-decoration: line-through; }
    .actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 10px; }

    .chip { display: inline-block; padding: 6px 12px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Completed { background: #e3f6ec; color: #12805c; }
    .chip--Failed { background: #fdecea; color: #a1261b; }
    .chip--r-partial { background: #fff3d6; color: #8a5a00; }
    .chip--r-full { background: #e4e8f1; color: #44506b; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 38px; padding: 0 16px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 14px; font-weight: 600; cursor: pointer; white-space: nowrap; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover { background: #f4f7fd; }
    .btn--danger-light { border: 1px solid #f3c2bd; background: #fff; color: #d93025; }
    .btn--danger-light:hover { background: #fdecea; }
    @media (max-width: 760px) {
      .tx { grid-template-columns: 1fr; gap: 12px; }
      .tx__side { flex-direction: row; flex-wrap: wrap; align-items: center; justify-content: space-between; text-align: left; padding-top: 10px; border-top: 1px solid #e3e8f3; }
      .actions { margin-top: 0; }
      .refund { flex-direction: column; }
      .refund__actions { justify-content: flex-start; }
    }
    .changes { display: grid; gap: 6px; margin: 6px 0 0; padding: 0; list-style: none; }
    .changes li { padding: 8px 12px; border-radius: 10px; background: #eef3fe; color: #1b47b0; font-size: 13px; line-height: 1.5; overflow-wrap: anywhere; }
    .changes small { color: #5d6b8a; font-size: 12px; }
  `,
})
export class TransactionCardComponent {
  readonly item = input.required<TransactionItem>();
  readonly showContract = input(false);

  readonly resolve = output<ResolveRequest>();
  readonly refund = output<TransactionItem>();
  readonly resolveRefund = output<RefundDecisionRequest>();

  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.item().purpose]);
  readonly methodLabel = computed(() => METHOD_LABELS[this.item().method]);
  readonly statusLabel = computed(() => STATUS_LABELS[this.item().status]);

  readonly converted = computed(() => this.item().paidCurrencyCode !== this.item().originalCurrencyCode);
  readonly rate = computed(() => formatRate(this.item().appliedRate));
  readonly confirmedOn = computed(() => {
    const at = this.item().executedAtUtc;
    return at ? formatTimestamp(at) : '';
  });

  readonly state = computed(() => refundState(this.item()));
  readonly stateLabel = computed(() => {
    const s = this.state();
    return s === 'none' ? '' : REFUND_STATE_LABELS[s];
  });
  readonly refunded = computed(() => refundedAmount(this.item()));

  readonly contractLink = computed(() =>
    this.item().contractType === 'Sale' ? ['/contracts/sales', this.item().contractId] : ['/contracts', this.item().contractId],
  );
  
  readonly changeCurrency = output<TransactionItem>();

  changeText(c: CurrencyChange): string {
    return changeLine(c, this.item().originalCurrencyCode);
  }

  stamp(value: string): string {
    return formatTimestamp(value);
  }

  decide(refund: TransactionRefund, action: 'confirm' | 'fail'): void {
    this.resolveRefund.emit({ item: this.item(), refund, action });
  }

  refundStatusLabel(status: RefundStatus): string {
    return REFUND_STATUS_LABELS[status];
  }

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  date(value: string): string {
    return formatDateOnly(value);
  }
}