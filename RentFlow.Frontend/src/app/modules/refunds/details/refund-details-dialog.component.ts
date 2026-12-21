import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, computed, inject, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { RefundDetails } from '../refund.models';
import { RefundService } from '../services/refund.service';
import { REFUND_STATUS_HINTS, REFUND_STATUS_LABELS } from '../shared/refund-labels';

const FOCUSABLE = 'a[href], button:not([disabled]), summary, input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

@Component({
  selector: 'app-refund-details-dialog',
  standalone: true,
  imports: [RouterLink],
  template: `
    <div class="overlay" (click)="closed.emit()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="rd-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="rd-title">Detalji povrata</h2>
          <button type="button" id="rd-close" class="x" aria-label="Zatvori" (click)="closed.emit()">✕</button>
        </header>

        @if (loading()) {
          <p class="state">Učitavanje povrata...</p>
        } @else if (loadError() === 'notFound') {
          <div class="state">
            <p>Povrat ne postoji ili nemate pravo da ga vidite.</p>
            <button type="button" class="btn btn--light" (click)="closed.emit()">Zatvori</button>
          </div>
        } @else if (loadError() === 'failed') {
          <div class="state state--error">
            <p>Povrat se nije mogao učitati.</p>
            <button type="button" class="btn" (click)="load()">Pokušaj ponovo</button>
          </div>
        } @else if (details(); as d) {
          <div class="statusrow">
            <span [class]="'chip chip--' + d.refund.status">{{ statusLabel() }}</span>
            <span class="muted">{{ statusHint() }}</span>
          </div>

          <section class="box">
            <h3>Povrat</h3>
            <dl class="meta">
              <div><dt>Iznos povrata</dt><dd>{{ money(d.refund.amount, d.refund.currencyCode) }}</dd></div>
              <div><dt>Datum povrata</dt><dd>{{ date(d.refund.refundDate) }}</dd></div>
              <div><dt>Vraća</dt><dd>{{ d.refund.receiverName }}</dd></div>
              <div><dt>Prima</dt><dd>{{ d.refund.payerName }}</dd></div>
              <div><dt>Evidentirao</dt><dd>{{ d.refund.createdByName }}, {{ stamp(d.refund.createdAtUtc) }}</dd></div>
              @if (d.refund.resolvedByName; as who) {
                <div>
                  <dt>{{ d.refund.status === 'Failed' ? 'Odbio' : 'Potvrdio' }}</dt>
                  <dd>{{ who }}@if (d.refund.executedAtUtc; as at) {, {{ stamp(at) }}}</dd>
                </div>
              }
            </dl>
            @if (d.refund.reason) { <p class="msg"><b>Razlog:</b> {{ d.refund.reason }}</p> }
            @if (d.refund.resolutionNote) { <p class="msg msg--reply"><b>Napomena:</b> {{ d.refund.resolutionNote }}</p> }
          </section>

          <section class="box">
            <h3>Originalna uplata</h3>
            <dl class="meta">
              <div><dt>Dokument</dt><dd>{{ d.refund.documentNumber }}</dd></div>
              <div><dt>Svrha</dt><dd>{{ purpose() }}</dd></div>
              <div><dt>Uplaćeno</dt><dd>{{ money(d.refund.paymentAmount, d.refund.paymentCurrencyCode) }}</dd></div>
              <div><dt>Ovaj povrat iz uplate</dt><dd>{{ money(d.refund.transactionAmount, d.refund.paymentCurrencyCode) }}</dd></div>
              <div><dt>Učinak na obavezu</dt><dd>{{ money(d.refund.contractAmount, d.refund.contractCurrencyCode) }}</dd></div>
            </dl>
            <p class="muted keep">Originalna uplata ostaje u historiji nepromijenjena.</p>
            <a class="link" [routerLink]="contractLink()" (click)="closed.emit()">Pogledaj ugovor</a>
          </section>

          <section class="box">
            <h3>Kako je izračunato</h3>
            <details class="how">
              <summary>{{ d.formula }}</summary>
              <ol class="steps">
                @for (s of d.steps; track $index) { <li>{{ s }}</li> }
              </ol>
              @if (converted()) {
                <p class="muted">Kurs uz povrat: 1 {{ d.refund.paymentCurrencyCode }} = {{ rate(d.refund.appliedRate) }} {{ d.refund.currencyCode }}</p>
              }
            </details>

            @if (d.verified) {
              <p class="ok" role="status">Provjereno: iznos odgovara sačuvanim kursevima i pravilima zaokruživanja.</p>
            } @else {
              <div class="alert" role="alert">
                <b>Preračun se ne slaže s onim što je sačuvano:</b>
                <ul>@for (p of d.problems; track $index) { <li>{{ p }}</li> }</ul>
              </div>
            }
          </section>

          <div class="actions"><button type="button" class="btn btn--light" (click)="closed.emit()">Zatvori</button></div>
        }
      </div>
    </div>
  `,
  styles: `
    :host { color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, h3, p, dl, dd, ul, ol { margin: 0; }
    .overlay { position: fixed; inset: 0; z-index: 310; display: grid; place-items: start center; padding: 32px 16px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 640px; padding: 24px 28px 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 16px; }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .x { display: grid; place-items: center; width: 38px; height: 38px; border: 0; border-radius: 50%; background: #f1f4fa; color: #14213d; font-size: 15px; cursor: pointer; }
    .x:hover { background: #e3e8f3; }
    .state { padding: 40px 0; text-align: center; color: #5d6b8a; display: flex; flex-direction: column; align-items: center; gap: 12px; }
    .state--error p { color: #d93025; }
    .statusrow { display: flex; align-items: center; flex-wrap: wrap; gap: 8px 14px; margin-bottom: 16px; }
    .muted { color: #5d6b8a; font-size: 13px; }
    .keep { margin-top: 10px; }
    .chip { display: inline-block; padding: 7px 14px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Completed { background: #e3f6ec; color: #12805c; }
    .chip--Failed { background: #fdecea; color: #a1261b; }
    .box { margin-bottom: 14px; padding: 16px 18px; border: 1px solid #e3e8f3; border-radius: 12px; }
    .box h3 { margin-bottom: 10px; color: #5d6b8a; font-size: 12px; font-weight: 700; letter-spacing: .05em; text-transform: uppercase; }
    .meta { display: grid; gap: 6px; }
    .meta div { display: flex; flex-wrap: wrap; gap: 4px 14px; font-size: 14px; }
    .meta dt { min-width: 150px; color: #5d6b8a; }
    .meta dd { font-weight: 600; overflow-wrap: anywhere; }
    .msg { margin-top: 10px; padding: 10px 12px; border-radius: 10px; background: #f6f8fd; font-size: 14px; line-height: 1.55; white-space: pre-line; overflow-wrap: anywhere; }
    .msg--reply { background: #eef3fe; color: #1b47b0; }
    .link { display: inline-block; margin-top: 8px; color: #2158d8; font-size: 14px; font-weight: 600; text-decoration: none; }
    .link:hover { text-decoration: underline; }
    .how summary { cursor: pointer; padding: 10px 12px; border-radius: 10px; background: #f4f7fd; font-size: 14px; font-weight: 600; overflow-wrap: anywhere; }
    .how summary:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
    .steps { margin: 10px 0 8px; padding-left: 20px; font-size: 14px; line-height: 1.6; color: #14213d; }
    .ok { margin-top: 10px; padding: 10px 12px; border-radius: 10px; background: #e3f6ec; color: #12805c; font-size: 13px; line-height: 1.5; }
    .alert { margin-top: 10px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .alert ul { margin-top: 6px; padding-left: 18px; }
    .actions { display: flex; justify-content: flex-end; margin-top: 16px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover { background: #1b47b0; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover { background: #f4f7fd; }
    @media (max-width: 560px) { .overlay { padding: 8px; } .dialog { padding: 18px 16px 22px; } .meta dt { min-width: 0; } .btn { width: 100%; } }
  `,
})
export class RefundDetailsDialogComponent implements OnInit {
  private readonly api = inject(RefundService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly refundId = input.required<number>();
  readonly closed = output<void>();

  readonly details = signal<RefundDetails | null>(null);
  readonly loading = signal(true);
  readonly loadError = signal<'notFound' | 'failed' | null>(null);

  readonly statusLabel = computed(() => REFUND_STATUS_LABELS[this.details()!.refund.status]);
  readonly statusHint = computed(() => REFUND_STATUS_HINTS[this.details()!.refund.status]);
  readonly purpose = computed(() => PURPOSE_LABELS[this.details()!.refund.purpose]);
  readonly converted = computed(() => {
    const r = this.details()?.refund;
    return !!r && r.currencyCode !== r.paymentCurrencyCode;
  });

  readonly contractLink = computed(() => {
    const r = this.details()!.refund;
    return r.contractType === 'Sale' ? ['/contracts/sales', r.contractId] : ['/contracts', r.contractId];
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });
    afterNextRender(() => (this.host.nativeElement.querySelector('#rd-close') as HTMLElement | null)?.focus());
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.api.getById(this.refundId()).subscribe({
      next: (d) => {
        this.details.set(d);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        this.loadError.set(err.status === 404 ? 'notFound' : 'failed');
      },
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.closed.emit();
  }

  trapTab(event: KeyboardEvent): void {
    if (event.key !== 'Tab') return;
    const items = Array.from(this.host.nativeElement.querySelectorAll(FOCUSABLE) as NodeListOf<HTMLElement>);
    if (!items.length) return;

    const first = items[0];
    const last = items[items.length - 1];
    const active = this.document.activeElement;

    if (event.shiftKey && active === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();
      first.focus();
    }
  }

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  rate(value: number): string {
    return formatRate(value);
  }

  date(value: string): string {
    return formatDateOnly(value);
  }

  stamp(value: string): string {
    return formatTimestamp(value);
  }
}