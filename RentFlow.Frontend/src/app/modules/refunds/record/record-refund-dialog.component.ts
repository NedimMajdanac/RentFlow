import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { catchError, debounceTime, merge, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { formatDateOnly, formatTimestamp, todayIso } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { newIdempotencyKey } from '../../../core/utils/uuid';
import { moneyValidator } from '../../properties/shared/form-validators';
import { parseDecimal } from '../../properties/wizard/shared/parse-number';
import { exceedsLimit } from '../../transactions/shared/payment-limits';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { TransactionItem } from '../../transactions/transaction.models';
import { RecordRefundResult, RefundQuote } from '../refund.models';
import { RefundService } from '../services/refund.service';
import { effectHint, pendingRefundAmount, refundedAmount } from '../shared/refund-math';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

type FieldName = 'amount' | 'refundCurrencyId' | 'date' | 'reason';

const SERVER_FIELDS: Record<string, FieldName> = {
  amount: 'amount',
  refundCurrencyId: 'refundCurrencyId',
  refundDate: 'date',
  reason: 'reason',
};

const notInFuture = (today: string): ValidatorFn => (c: AbstractControl): ValidationErrors | null =>
  c.value && String(c.value) > today ? { future: true } : null;

const notBlank: ValidatorFn = (c: AbstractControl): ValidationErrors | null =>
  String(c.value ?? '').trim() ? null : { required: true };

@Component({
  selector: 'app-record-refund-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="onOverlayClick()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="rf-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="rf-title">Povrat novca</h2>
          <p class="summary">
            <strong>{{ purposeLabel() }}: {{ money(payment().paidAmount, payment().paidCurrencyCode) }}</strong>
            <span>{{ payment().propertyTitle }} · {{ payment().documentNumber }}</span>
            <span>Uplata od {{ date(payment().paymentDate) }} · platilac {{ payment().payerName }}</span>
            <span>
              Već vraćeno {{ money(alreadyRefunded(), payment().paidCurrencyCode) }}@if (alreadyReserved() > 0) {, na čekanju {{ money(alreadyReserved(), payment().paidCurrencyCode) }}}
              · preostalo za povrat <b>{{ money(refundable(), payment().paidCurrencyCode) }}</b>
            </span>
          </p>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          <!-- amount and currency -->
          <div class="grid2">
            <div class="field">
              <label for="rf-amount">Iznos povrata ({{ payment().paidCurrencyCode }})</label>
              <input id="rf-amount" type="text" inputmode="decimal" formControlName="amount" placeholder="Npr. 100"
                     aria-describedby="rf-amount-hint"
                     [class.is-invalid]="fieldError('amount')" [attr.aria-invalid]="fieldError('amount') ? true : null" />
              <small class="hint" id="rf-amount-hint">
                Najviše {{ money(refundable(), payment().paidCurrencyCode) }}.
                <button type="button" class="text-btn" (click)="fillAll()">Cijeli preostali iznos</button>
              </small>
              @if (fieldError('amount'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>

            <div class="field">
              <label for="rf-currency">Vraća se u valuti</label>
              <select id="rf-currency" formControlName="refundCurrencyId"
                      [class.is-invalid]="fieldError('refundCurrencyId')" [attr.aria-invalid]="fieldError('refundCurrencyId') ? true : null">
                <option [ngValue]="null" disabled>Odaberite valutu...</option>
                @for (c of currencies(); track c.id) { <option [ngValue]="c.id">{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</option> }
              </select>
              @if (currenciesError()) {
                <small class="error" role="alert">
                  Valute se nisu učitale.
                  <button type="button" class="text-btn" (click)="loadCurrencies()">Pokušaj ponovo</button>
                </small>
              } @else if (fieldError('refundCurrencyId'); as e) {
                <small class="error" role="alert">{{ e }}</small>
              }
            </div>
          </div>

          <!-- live conversion: shown only when the money is returned in another currency than the payment's -->
          @if (needsConversion()) {
            <div class="quote" aria-live="polite">
              @if (quoteBusy()) {
                <small>Računanje preračuna...</small>
              } @else if (quoteError(); as e) {
                <small class="error">{{ e }}</small>
              } @else if (quote(); as q) {
                <strong>Vraća se: {{ money(q.refundAmount, q.refundCurrencyCode) }}</strong>
                <small>
                  Kurs: 1 {{ q.paymentCurrencyCode }} = {{ rate(q.appliedRate) }} {{ q.refundCurrencyCode }}
                  @if (q.rateValidFromUtc) { (važi od {{ stamp(q.rateValidFromUtc) }}) }.
                  Kurs važeći na dan povrata se čuva uz povrat.
                </small>
              } @else {
                <small>Unesite iznos da vidite preračun.</small>
              }
            </div>
          }

          <!-- date -->
          <div class="field">
            <label for="rf-date">Datum povrata</label>
            <input id="rf-date" type="date" formControlName="date" [min]="payment().paymentDate" [max]="today"
                   [class.is-invalid]="fieldError('date')" [attr.aria-invalid]="fieldError('date') ? true : null" />
            @if (fieldError('date'); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>

          <!-- status -->
          <fieldset class="field radios">
            <legend>Status povrata</legend>
            <label class="radio">
              <input type="radio" formControlName="status" value="Completed" />
              <span><b>Vraćeno</b><small>Novac je vraćen i povrat se odmah potvrđuje.</small></span>
            </label>
            <label class="radio">
              <input type="radio" formControlName="status" value="Pending" />
              <span><b>Na čekanju</b><small>Povrat je dogovoren, ali novac još nije vraćen. Iznos se rezerviše.</small></span>
            </label>
          </fieldset>

          <!-- reason -->
          <div class="field">
            <label for="rf-reason">Razlog povrata</label>
            <textarea id="rf-reason" rows="3" formControlName="reason" placeholder="Npr. depozit se vraća po završetku najma"
                      [class.is-invalid]="fieldError('reason')" [attr.aria-invalid]="fieldError('reason') ? true : null"></textarea>
            <div class="counter">{{ form.controls.reason.value.length }} / 500</div>
            @if (fieldError('reason'); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>

          @if (hint()) { <p class="note">{{ hint() }}</p> }

          <div class="actions">
            <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
            <button type="submit" class="btn" [disabled]="submitDisabled()">{{ submitting() ? 'Čuvanje...' : 'Evidentiraj povrat' }}</button>
          </div>
        </form>
      </div>
    </div>
  `,
  styles: `
    :host { color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, p { margin: 0; }
    .overlay { position: fixed; inset: 0; z-index: 310; display: grid; place-items: start center; padding: 32px 16px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 560px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .summary { display: flex; flex-direction: column; gap: 2px; margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .summary strong { overflow-wrap: anywhere; }
    .summary span { color: #5d6b8a; overflow-wrap: anywhere; }
    .summary b { color: #14213d; }
    form { margin-top: 18px; }
    .grid2 { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
    .field { margin-bottom: 16px; }
    .field label, .radios legend { display: block; margin-bottom: 6px; padding: 0; font-size: 14px; font-weight: 700; }
    input[type='text'], input[type='date'], select, textarea { width: 100%; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    input[type='text'], input[type='date'], select { height: 44px; padding: 0 12px; }
    textarea { padding: 12px; line-height: 1.5; resize: vertical; }
    select { padding-right: 36px; cursor: pointer; appearance: none; background: #fff url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'%3E%3Cpath d='M1 1l5 5 5-5' fill='none' stroke='%2314213d' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'/%3E%3C/svg%3E") no-repeat right 14px center; }
    input:focus, select:focus, textarea:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .hint { display: block; margin-top: 6px; color: #5d6b8a; font-size: 13px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .counter { margin-top: 4px; text-align: right; color: #5d6b8a; font-size: 12px; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .note { margin: 0 0 4px; padding: 10px 12px; border-radius: 10px; background: #eef3fe; color: #1b47b0; font-size: 13px; line-height: 1.5; }
    .quote { display: flex; flex-direction: column; gap: 3px; margin: -4px 0 16px; padding: 12px 14px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .quote small { color: #5d6b8a; font-size: 13px; line-height: 1.5; }
    .quote .error { margin: 0; }
    .radios { border: 0; padding: 0; margin: 0 0 16px; min-width: 0; }
    .radio { display: flex; align-items: flex-start; gap: 12px; margin-bottom: 8px; padding: 10px 12px; border: 1px solid #e3e8f3; border-radius: 10px; cursor: pointer; }
    .radio:has(input:checked) { border-color: #2158d8; background: #f4f7fd; }
    .radio input { width: 18px; height: 18px; margin-top: 2px; flex: none; accent-color: #2158d8; }
    .radio span { display: flex; flex-direction: column; gap: 2px; font-size: 14px; }
    .radio small { color: #5d6b8a; font-size: 13px; }
    .text-btn { padding: 0; border: 0; background: none; color: #2158d8; font: inherit; font-size: 13px; font-weight: 600; cursor: pointer; }
    .text-btn:hover { text-decoration: underline; }
    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } .grid2 { grid-template-columns: 1fr; gap: 0; } .actions { flex-direction: column-reverse; } .btn { width: 100%; } }
  `,
})
export class RecordRefundDialogComponent implements OnInit {
  private readonly api = inject(RefundService);
  private readonly currencyService = inject(CurrencyService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly payment = input.required<TransactionItem>();

  readonly saved = output<RecordRefundResult>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly today = todayIso();
  readonly currencies = signal<Currency[]>([]);
  readonly currenciesError = signal(false);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  private minDate = '';
  private limit: number | null = null;

  private readonly idempotencyKey = newIdempotencyKey();

  readonly refundCurrencySig = signal<number | null>(null);

  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.payment().purpose]);
  readonly refundable = computed(() => this.payment().refundableAmount);
  readonly alreadyRefunded = computed(() => refundedAmount(this.payment()));
  readonly alreadyReserved = computed(() => pendingRefundAmount(this.payment()));
  readonly hint = computed(() => effectHint(this.payment().purpose));

  readonly paymentCurrencyId = computed(
    () => this.currencies().find((c) => c.code === this.payment().paidCurrencyCode)?.id ?? null,
  );
  readonly needsConversion = computed(() => {
    const payment = this.paymentCurrencyId();
    const refund = this.refundCurrencySig();
    return payment !== null && refund !== null && payment !== refund;
  });

  readonly quote = signal<RefundQuote | null>(null);
  readonly quoteBusy = signal(false);
  readonly quoteError = signal<string | null>(null);

  readonly submitDisabled = computed(
    () =>
      this.submitting() ||
      this.quoteBusy() ||
      this.quoteError() !== null ||
      (this.needsConversion() && this.quote() === null),
  );

  readonly form = new FormGroup({
    amount: new FormControl('', {
      nonNullable: true,
      validators: [moneyValidator({ required: true, allowZero: false }), this.limitValidator()],
    }),
    refundCurrencyId: new FormControl<number | null>(null, { validators: [Validators.required] }),
    date: new FormControl(todayIso(), {
      nonNullable: true,
      validators: [Validators.required, notInFuture(todayIso()), this.notBeforePaymentValidator()],
    }),
    status: new FormControl<'Completed' | 'Pending'>('Completed', { nonNullable: true }),
    reason: new FormControl('', { nonNullable: true, validators: [notBlank, Validators.maxLength(500)] }),
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });

    const c = this.form.controls;

    c.refundCurrencyId.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => this.refundCurrencySig.set(id));

    merge(c.amount.valueChanges, c.refundCurrencyId.valueChanges, c.date.valueChanges)
      .pipe(
        tap(() => {
          this.quote.set(null);
          this.quoteError.set(null);
          this.quoteBusy.set(this.quoteRequest() !== null);
        }),
        debounceTime(350),
        switchMap(() => {
          const request = this.quoteRequest();
          if (!request) {
            this.quoteBusy.set(false);
            return of(null);
          }
          return this.api.quote(request).pipe(
            catchError((err: HttpErrorResponse) => {
              this.quoteError.set(this.quoteMessage(err));
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((q) => {
        this.quote.set(q);
        this.quoteBusy.set(false);
      });

    afterNextRender(() => this.host.nativeElement.querySelector('#rf-amount')?.focus());
  }

  ngOnInit(): void {
    const p = this.payment();
    this.minDate = p.paymentDate;
    this.limit = p.refundableAmount;
    this.form.controls.date.updateValueAndValidity({ emitEvent: false });
    this.loadCurrencies();
  }

  loadCurrencies(): void {
    this.currenciesError.set(false);
    this.currencyService.getAll().subscribe({
      next: (list) => {
        this.currencies.set(list);

        const control = this.form.controls.refundCurrencyId;
        if (control.value === null) control.setValue(this.paymentCurrencyId());
      },
      error: () => this.currenciesError.set(true),
    });
  }

  private limitValidator(): ValidatorFn {
    return (c: AbstractControl): ValidationErrors | null => {
      const n = parseDecimal(c.value);
      if (n === null || Number.isNaN(n) || n <= 0) return null; // the other validators report these
      return exceedsLimit(n, this.limit) ? { exceeds: true } : null;
    };
  }

  private notBeforePaymentValidator(): ValidatorFn {
    return (c: AbstractControl): ValidationErrors | null =>
      c.value && this.minDate && String(c.value) < this.minDate ? { before: true } : null;
  }

  fillAll(): void {
    const control = this.form.controls.amount;
    control.setValue(String(this.refundable()));
    control.markAsDirty();
  }

  private quoteRequest() {
    if (!this.needsConversion()) return null;

    const f = this.form.controls;
    const amount = parseDecimal(f.amount.value);
    const errors = f.amount.errors;

    if (
      amount === null || Number.isNaN(amount) || amount <= 0 ||
      errors?.['decimals'] || errors?.['max'] || errors?.['exceeds'] || f.date.invalid
    ) {
      return null;
    }

    return {
      transactionId: this.payment().id,
      amount,
      refundCurrencyId: f.refundCurrencyId.value as number,
      refundDate: f.date.value,
    };
  }

  private quoteMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Preračun trenutno nije moguć.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Preračun trenutno nije moguć.';
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  close(): void {
    if (!this.submitting()) this.closed.emit();
  }

  onOverlayClick(): void {
    if (!this.form.dirty) this.close();
  }

  trapTab(event: KeyboardEvent): void {
    if (event.key !== 'Tab') return;
    const items = Array.from(
      this.host.nativeElement.querySelectorAll(FOCUSABLE) as NodeListOf<HTMLElement>,
    );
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

  fieldError(name: FieldName): string | null {
    const c = this.form.controls[name];
    if (!(c.touched || c.dirty)) return null;
    if (c.errors?.['server']) return c.errors['server'];

    switch (name) {
      case 'amount':
        if (c.errors?.['required']) return 'Unesite iznos.';
        if (c.errors?.['number']) return 'Unesite ispravan iznos.';
        if (c.errors?.['decimals']) return 'Najviše dvije decimale.';
        if (c.errors?.['positive']) return 'Iznos mora biti veći od nule.';
        if (c.errors?.['max']) return 'Iznos je prevelik.';
        if (c.errors?.['exceeds']) {
          return `Iznos je veći od preostalog za povrat (${this.money(this.refundable(), this.payment().paidCurrencyCode)}).`;
        }
        return null;
      case 'refundCurrencyId':
        return c.errors?.['required'] ? 'Odaberite valutu.' : null;
      case 'date':
        if (c.errors?.['required']) return 'Unesite datum povrata.';
        if (c.errors?.['future']) return 'Datum povrata ne može biti u budućnosti.';
        if (c.errors?.['before']) return 'Datum povrata ne može biti prije datuma uplate.';
        return null;
      case 'reason':
        if (c.errors?.['required']) return 'Unesite razlog povrata.';
        if (c.errors?.['maxlength']) return 'Najviše 500 znakova.';
        return null;
    }
  }

  submit(): void {
    if (this.submitting()) return;
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }
    if (this.needsConversion() && !this.quote()) return; 

    const v = this.form.getRawValue();

    this.submitting.set(true);
    this.api
      .record({
        transactionId: this.payment().id,
        amount: parseDecimal(v.amount) as number,
        refundCurrencyId: v.refundCurrencyId,
        refundDate: v.date,
        status: v.status,
        reason: v.reason.trim(),
        idempotencyKey: this.idempotencyKey,
      })
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.saved.emit(res);
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.handleError(err);
        },
      });
  }

  private handleError(err: HttpErrorResponse): void {
    const rest: string[] = [];
    let matched = false;

    for (const [key, messages] of Object.entries(extractFieldErrors(err))) {
      const control = SERVER_FIELDS[key] ? this.form.controls[SERVER_FIELDS[key]] : null;
      if (control) {
        control.setErrors({ server: messages[0] });
        control.markAsTouched();
        matched = true;
      } else {
        rest.push(...messages);
      }
    }

    if (rest.length) this.error.set(rest.join(' '));
    else if (!matched) this.error.set(this.messageFor(err));

    if (err.status === 400 || err.status === 404 || err.status === 409) this.stale.emit();
    this.focusFirstInvalid();
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    const fromServer = err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 404) return 'Uplata više ne postoji ili je ne možete vratiti.';
    if (err.status === 409) return fromServer ?? 'Podaci su u međuvremenu izmijenjeni. Osvježeno je novo stanje, pokušajte ponovo.';
    return fromServer ?? 'Evidentiranje nije uspjelo. Pokušajte ponovo.';
  }

  private focusFirstInvalid(): void {
    setTimeout(() => {
      const invalidControl = this.host.nativeElement.querySelector('[aria-invalid="true"]') as HTMLElement | null;
      invalidControl?.focus();
    });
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