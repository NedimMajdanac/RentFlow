import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { ResolveRequest, TransactionItem } from '../transaction.models';
import { METHOD_LABELS, PURPOSE_LABELS, STATUS_LABELS } from './transaction-labels';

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

        @for (r of item().refunds; track r.id) {
          <p class="refund">Povrat: {{ money(r.amount, r.currencyCode) }} · {{ r.reason || 'bez razloga' }} · {{ stamp(r.createdAtUtc) }}</p>
        }
      </div>

      <div class="tx__side">
        <strong class="amount" [class.amount--failed]="item().status === 'Failed'">
          {{ money(item().originalAmount, item().originalCurrencyCode) }}
        </strong>

        @if (converted()) {
          <small>Plaćeno: {{ money(item().paidAmount, item().paidCurrencyCode) }}</small>
          <small>1 {{ item().originalCurrencyCode }} = {{ rate() }} {{ item().paidCurrencyCode }}</small>
        }

        @if (item().canResolve) {
          <div class="actions">
            <button type="button" class="btn btn--sm" (click)="resolve.emit({ item: item(), action: 'confirm' })">Potvrdi uplatu</button>
            <button type="button" class="btn btn--sm btn--danger-light" (click)="resolve.emit({ item: item(), action: 'fail' })">Odbij</button>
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
    .refund { margin-top: 2px; padding: 8px 12px; border-radius: 10px; background: #fff3d6; color: #8a5a00; font-size: 13px; overflow-wrap: anywhere; }
    .tx__side { display: flex; flex-direction: column; align-items: flex-end; gap: 4px; text-align: right; }
    .tx__side small { color: #5d6b8a; font-size: 13px; }
    .amount { font-size: 20px; font-weight: 800; white-space: nowrap; }
    .amount--failed { color: #8a97b3; text-decoration: line-through; }
    .actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 10px; }
    .chip { display: inline-block; padding: 6px 12px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Completed { background: #e3f6ec; color: #12805c; }
    .chip--Failed { background: #fdecea; color: #a1261b; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 38px; padding: 0 16px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 14px; font-weight: 600; cursor: pointer; white-space: nowrap; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .btn--danger-light { border: 1px solid #f3c2bd; background: #fff; color: #d93025; }
    .btn--danger-light:hover { background: #fdecea; }
    @media (max-width: 760px) {
      .tx { grid-template-columns: 1fr; gap: 12px; }
      .tx__side { flex-direction: row; flex-wrap: wrap; align-items: center; justify-content: space-between; text-align: left; padding-top: 10px; border-top: 1px solid #e3e8f3; }
      .actions { margin-top: 0; }
    }
  `,
})
export class TransactionCardComponent {
  readonly item = input.required<TransactionItem>();
  readonly showContract = input(false);

  readonly resolve = output<ResolveRequest>();

  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.item().purpose]);
  readonly methodLabel = computed(() => METHOD_LABELS[this.item().method]);
  readonly statusLabel = computed(() => STATUS_LABELS[this.item().status]);

  readonly converted = computed(() => this.item().paidCurrencyCode !== this.item().originalCurrencyCode);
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

  stamp(value: string): string {
    return formatTimestamp(value);
  }
}