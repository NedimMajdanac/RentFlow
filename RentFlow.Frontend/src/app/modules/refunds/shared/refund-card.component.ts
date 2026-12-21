import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { RefundItem, RefundListDecision } from '../refund.models';
import { REFUND_STATUS_HINTS, REFUND_STATUS_LABELS } from './refund-labels';

@Component({
  selector: 'app-refund-card',
  standalone: true,
  imports: [RouterLink],
  template: `
    <article class="rf" [class.rf--pending]="item().status === 'Pending'">
      <div class="rf__main">
        <div class="rf__titlerow">
          <strong class="rf__title">Povrat: {{ purposeLabel() }}</strong>
          <span [class]="'chip chip--' + item().status">{{ statusLabel() }}</span>
        </div>

        <a class="rf__contract" [routerLink]="contractLink()">{{ item().propertyTitle }}</a>
        <small class="rf__people">{{ item().documentNumber }} · {{ item().receiverName }} → {{ item().payerName }}</small>

        <dl class="meta">
          <div><dt>Datum povrata</dt><dd>{{ date(item().refundDate) }}</dd></div>
          <div><dt>Evidentirao</dt><dd>{{ item().createdByName }}</dd></div>
          @if (item().resolvedByName; as who) {
            <div>
              <dt>{{ item().status === 'Failed' ? 'Odbio' : 'Potvrdio' }}</dt>
              <dd>{{ who }}@if (confirmedOn(); as on) {, {{ on }}}</dd>
            </div>
          }
        </dl>

        @if (item().reason) { <p class="note"><b>Razlog:</b> {{ item().reason }}</p> }
        @if (item().resolutionNote) { <p class="note note--reply"><b>Napomena:</b> {{ item().resolutionNote }}</p> }
      </div>

      <div class="rf__side">
        <strong class="amount" [class.amount--failed]="item().status === 'Failed'">{{ money(item().amount, item().currencyCode) }}</strong>
        <small>{{ hint() }}</small>

        @if (converted()) {
          <small>Iz uplate: {{ money(item().transactionAmount, item().paymentCurrencyCode) }}</small>
          <small>1 {{ item().paymentCurrencyCode }} = {{ rate() }} {{ item().currencyCode }}</small>
        }
        <small>Učinak na obavezu: {{ money(item().contractAmount, item().contractCurrencyCode) }}</small>

        <div class="actions">
          @if (item().canResolve) {
            <button type="button" class="btn btn--sm" (click)="resolve.emit({ item: item(), action: 'confirm' })">Potvrdi povrat</button>
            <button type="button" class="btn btn--sm btn--danger-light" (click)="resolve.emit({ item: item(), action: 'fail' })">Odbij</button>
          }
          <button type="button" class="btn btn--sm btn--light" (click)="details.emit(item())">Detalji</button>
        </div>
      </div>
    </article>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    dl, p { margin: 0; }
    .rf { display: grid; grid-template-columns: minmax(0, 1fr) 240px; gap: 20px; padding: 16px 18px; border: 1px solid #e3e8f3; border-radius: 14px; background: #fff; }
    .rf--pending { border-color: #f3d58f; box-shadow: 0 0 0 1px #f3d58f; }
    .rf__main { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
    .rf__titlerow { display: flex; align-items: center; flex-wrap: wrap; gap: 10px; }
    .rf__title { font-size: 17px; }
    .rf__contract { color: #14213d; font-size: 15px; font-weight: 700; text-decoration: none; overflow-wrap: anywhere; }
    .rf__contract:hover { color: #2158d8; text-decoration: underline; }
    .rf__people { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }
    .meta { display: flex; flex-wrap: wrap; gap: 4px 24px; margin-top: 4px; }
    .meta div { display: flex; gap: 8px; font-size: 14px; }
    .meta dt { color: #5d6b8a; }
    .meta dd { margin: 0; font-weight: 600; overflow-wrap: anywhere; }
    .note { margin-top: 4px; padding: 9px 12px; border-radius: 10px; background: #f6f8fd; font-size: 14px; line-height: 1.5; overflow-wrap: anywhere; }
    .note--reply { background: #eef3fe; color: #1b47b0; }
    .rf__side { display: flex; flex-direction: column; align-items: flex-end; gap: 4px; text-align: right; }
    .rf__side small { color: #5d6b8a; font-size: 13px; }
    .amount { font-size: 20px; font-weight: 800; white-space: nowrap; }
    .amount--failed { color: #8a97b3; text-decoration: line-through; }
    .actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 10px; }
    .chip { display: inline-block; padding: 6px 12px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Completed { background: #e3f6ec; color: #12805c; }
    .chip--Failed { background: #fdecea; color: #a1261b; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 38px; padding: 0 16px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 14px; font-weight: 600; cursor: pointer; white-space: nowrap; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover { background: #f4f7fd; }
    .btn--danger-light { border: 1px solid #f3c2bd; background: #fff; color: #d93025; }
    .btn--danger-light:hover { background: #fdecea; }
    @media (max-width: 760px) {
      .rf { grid-template-columns: 1fr; gap: 12px; }
      .rf__side { align-items: flex-start; text-align: left; padding-top: 10px; border-top: 1px solid #e3e8f3; }
      .actions { justify-content: flex-start; margin-top: 6px; }
    }
  `,
})
export class RefundCardComponent {
  readonly item = input.required<RefundItem>();

  readonly resolve = output<RefundListDecision>();
  readonly details = output<RefundItem>();

  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.item().purpose]);
  readonly statusLabel = computed(() => REFUND_STATUS_LABELS[this.item().status]);
  readonly hint = computed(() => REFUND_STATUS_HINTS[this.item().status]);

  readonly converted = computed(() => this.item().currencyCode !== this.item().paymentCurrencyCode);
  readonly rate = computed(() => formatRate(this.item().appliedRate));
  readonly confirmedOn = computed(() => {
    const at = this.item().executedAtUtc;
    return at ? formatTimestamp(at) : '';
  });

  readonly contractLink = computed(() =>
    this.item().contractType === 'Sale' ? ['/contracts/sales', this.item().contractId] : ['/contracts', this.item().contractId],
  );

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  date(value: string): string {
    return formatDateOnly(value);
  }
}