import { Component, computed, input, output } from '@angular/core';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { LedgerEntry } from '../ledger.models';
import { conversionLine, contractLink, originalLine, peopleLine, refundedLine, signedAmount } from './ledger-format';
import { DIRECTION_LABELS, KIND_LABELS, STATUS_LABELS, statusHint } from './ledger-labels';


@Component({
  selector: 'app-ledger-entry-card',
  standalone: false,
  template: `
    <article class="le" [class.le--pending]="entry().status === 'Pending'" [class.le--refund]="entry().kind === 'Refund'">
      <div class="le__main">
        <div class="le__titlerow">
          <span [class]="'kind kind--' + entry().kind">{{ kindLabel() }}</span>
          <strong class="le__title">{{ purposeLabel() }}</strong>
          <span [class]="'chip chip--' + entry().status">{{ statusLabel() }}</span>
          @if (showDirection() && entry().direction !== 'None') {
            <span [class]="'dir dir--' + entry().direction">{{ directionLabel() }}</span>
          }
        </div>

        <a class="le__contract" [routerLink]="link()">{{ entry().propertyTitle }}</a>
        <small class="le__people">{{ entry().documentNumber }} · {{ people() }}</small>

        <dl class="meta">
          <div><dt>Datum</dt><dd>{{ date(entry().date) }}</dd></div>
          <div><dt>{{ effectLabel() }}</dt><dd>{{ money(entry().contractAmount, entry().contractCurrencyCode) }}</dd></div>
          @if (executed(); as at) { <div><dt>Izvršeno</dt><dd>{{ at }}</dd></div> }
        </dl>

        @if (conversion(); as c) { <p class="conv"><b>Preračun:</b> {{ c }}</p> }
        @if (entry().note) { <p class="note"><b>{{ noteLabel() }}:</b> {{ entry().note }}</p> }
        @if (entry().resolutionNote) { <p class="note note--reply"><b>Napomena odluke:</b> {{ entry().resolutionNote }}</p> }

        <!-- a refund: the payment it returns, which stays in the history unchanged -->
        @if (entry().original; as o) {
          <div class="rel">
            <div class="rel__text">
              <b>Originalna uplata #{{ o.transactionId }}</b>
              <small>{{ original() }} · {{ originalStatus() }}</small>
              <small>Originalna uplata ostaje u historiji nepromijenjena.</small>
            </div>
            <button type="button" class="btn btn--sm btn--light" (click)="showTransaction.emit(o.transactionId)">Pogledaj uplatu i povrate</button>
          </div>
        }

        <!-- a payment: what was returned of it -->
        @if (refunded(); as r) {
          <div class="rel">
            <div class="rel__text"><b>{{ r }}</b></div>
            <button type="button" class="btn btn--sm btn--light" (click)="showTransaction.emit(entry().id)">Pokaži povrate</button>
          </div>
        }
      </div>

      <div class="le__side">
        <strong class="amount" [class.amount--in]="entry().direction === 'Incoming' && entry().status !== 'Failed'"
                [class.amount--failed]="entry().status === 'Failed'">{{ amount() }}</strong>
        <small>{{ hint() }}</small>

        <div class="actions">
          @if (entry().kind === 'Refund') {
            <button type="button" class="btn btn--sm" (click)="details.emit(entry().id)">Detalji</button>
          }
          <a class="btn btn--sm btn--light" [routerLink]="link()">Ugovor</a>
        </div>
      </div>
    </article>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    dl, p { margin: 0; }
    .le { display: grid; grid-template-columns: minmax(0, 1fr) 230px; gap: 20px; padding: 16px 18px; border: 1px solid #e3e8f3; border-radius: 14px; background: #fff; }
    .le--refund { background: #fffdf8; }
    .le--pending { border-color: #f3d58f; box-shadow: 0 0 0 1px #f3d58f; }
    .le__main { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
    .le__titlerow { display: flex; align-items: center; flex-wrap: wrap; gap: 10px; }
    .le__title { font-size: 17px; }
    .le__contract { color: #14213d; font-size: 15px; font-weight: 700; text-decoration: none; overflow-wrap: anywhere; }
    .le__contract:hover { color: #2158d8; text-decoration: underline; }
    .le__people { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }
    .meta { display: flex; flex-wrap: wrap; gap: 4px 24px; margin-top: 4px; }
    .meta div { display: flex; gap: 8px; font-size: 14px; }
    .meta dt { color: #5d6b8a; }
    .meta dd { margin: 0; font-weight: 600; overflow-wrap: anywhere; }
    .conv { margin-top: 2px; padding: 8px 12px; border-radius: 10px; background: #f4f7fd; font-size: 13px; line-height: 1.5; overflow-wrap: anywhere; }
    .note { margin-top: 2px; padding: 9px 12px; border-radius: 10px; background: #f6f8fd; font-size: 14px; line-height: 1.5; overflow-wrap: anywhere; }
    .note--reply { background: #eef3fe; color: #1b47b0; }

    .rel { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-top: 4px; padding: 10px 12px; border: 1px solid #e3e8f3; border-radius: 10px; background: #f9fafe; }
    .rel__text { display: flex; flex-direction: column; gap: 2px; min-width: 0; font-size: 14px; }
    .rel__text small { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }

    .le__side { display: flex; flex-direction: column; align-items: flex-end; gap: 4px; text-align: right; }
    .le__side small { color: #5d6b8a; font-size: 13px; }
    .amount { font-size: 20px; font-weight: 800; white-space: nowrap; }
    .amount--in { color: #12805c; }
    .amount--failed { color: #8a97b3; text-decoration: line-through; }
    .actions { display: flex; flex-wrap: wrap; justify-content: flex-end; gap: 8px; margin-top: 10px; }

    .kind { display: inline-block; padding: 6px 12px; border-radius: 8px; font-size: 12px; font-weight: 800; letter-spacing: .03em; text-transform: uppercase; white-space: nowrap; }
    .kind--Payment { background: #e6eefc; color: #2158d8; }
    .kind--Refund { background: #fff3d6; color: #8a5a00; }
    .chip, .dir { display: inline-block; padding: 6px 12px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Completed { background: #e3f6ec; color: #12805c; }
    .chip--Failed { background: #fdecea; color: #a1261b; }
    .dir--Incoming { background: #e3f6ec; color: #12805c; }
    .dir--Outgoing { background: #e4e8f1; color: #44506b; }

    .btn { display: inline-flex; align-items: center; justify-content: center; height: 38px; padding: 0 16px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 14px; font-weight: 600; text-decoration: none; cursor: pointer; white-space: nowrap; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover { background: #f4f7fd; }
    @media (max-width: 760px) {
      .le { grid-template-columns: 1fr; gap: 12px; }
      .le__side { flex-direction: row; flex-wrap: wrap; align-items: center; justify-content: space-between; text-align: left; padding-top: 10px; border-top: 1px solid #e3e8f3; }
      .actions { margin-top: 0; }
      .rel { flex-direction: column; align-items: flex-start; }
    }
  `,
})
export class LedgerEntryCardComponent {
  readonly entry = input.required<LedgerEntry>();
  readonly showDirection = input(true);

  readonly details = output<number>();
  readonly showTransaction = output<number>();

  readonly kindLabel = computed(() => KIND_LABELS[this.entry().kind]);
  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.entry().purpose]);
  readonly statusLabel = computed(() => STATUS_LABELS[this.entry().status]);
  readonly directionLabel = computed(() => DIRECTION_LABELS[this.entry().direction]);
  readonly hint = computed(() => statusHint(this.entry().kind, this.entry().status));

  readonly people = computed(() => peopleLine(this.entry()));
  readonly link = computed(() => contractLink(this.entry()));
  readonly amount = computed(() => signedAmount(this.entry()));
  readonly conversion = computed(() => conversionLine(this.entry()));
  readonly refunded = computed(() => refundedLine(this.entry()));
  readonly original = computed(() => originalLine(this.entry()));
  readonly originalStatus = computed(() => {
    const o = this.entry().original;
    return o ? STATUS_LABELS[o.status] : '';
  });

  readonly executed = computed(() => {
    const at = this.entry().executedAtUtc;
    return at ? formatTimestamp(at) : '';
  });

  readonly effectLabel = computed(() => (this.entry().kind === 'Refund' ? 'Učinak na obavezu' : 'Iznos ugovora'));
  readonly noteLabel = computed(() => (this.entry().kind === 'Refund' ? 'Razlog' : 'Napomena'));

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  date(value: string): string {
    return formatDateOnly(value);
  }
}