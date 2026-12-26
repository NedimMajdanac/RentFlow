import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Subject, catchError, debounceTime, merge, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { formatDateOnly, formatTimestamp, todayIso } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { newIdempotencyKey } from '../../../core/utils/uuid';
import { moneyValidator } from '../../properties/shared/form-validators';
import { parseDecimal } from '../../properties/wizard/shared/parse-number';
import { TransactionService } from '../services/transaction.service';
import { availablePurposes, exceedsLimit, remainingFor } from '../shared/payment-limits';
import { METHOD_OPTIONS, PURPOSE_LABELS } from '../shared/transaction-labels';
import {
  ContractPayments,
  Installment,
  PaymentMethod,
  PaymentQuote,
  RecordTransactionResult,
  TransactionPurpose,
} from '../transaction.models';
import { reviewedPaidAmount } from '../shared/currency-change';

const FOCUSABLE = 'a[href], button:not([disabled]), summary, input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

type FieldName = 'purpose' | 'installmentId' | 'amount' | 'paidCurrencyId' | 'date' | 'note';

const SERVER_FIELDS: Record<string, FieldName> = {
  purpose: 'purpose',
  installmentId: 'installmentId',
  amount: 'amount',
  paidCurrencyId: 'paidCurrencyId',
  currencyId: 'paidCurrencyId',
  paymentDate: 'date',
  note: 'note',
};

const notInFuture = (today: string): ValidatorFn => (c: AbstractControl): ValidationErrors | null =>
  c.value && String(c.value) > today ? { future: true } : null;

const notBlank: ValidatorFn = (c: AbstractControl): ValidationErrors | null =>
  String(c.value ?? '').trim() ? null : { required: true };

@Component({
  selector: 'app-record-payment-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="onOverlayClick()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="rp-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="rp-title">{{ isReceiver() ? 'Evidentiranje uplate' : 'Prijava uplate' }}</h2>
          <p class="summary">
            <strong>Dokument {{ payments().documentNumber }}</strong>
            <span>{{ payments().contractType === 'Rent' ? 'Ugovor o najmu' : 'Ugovor o kupoprodaji' }} · valuta ugovora {{ payments().currencyCode }}</span>
          </p>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          @if (!isReceiver()) {
            <p class="note note--top">
              Vlasnik mora potvrditi vašu uplatu. Do tada je prikazana kao „Na čekanju“ i rezerviše iznos, ali ne zatvara ratu.
            </p>
          }

          <!-- purpose -->
          <div class="field">
            <label for="rp-purpose">Vrsta uplate</label>
            <select id="rp-purpose" formControlName="purpose"
                    [class.is-invalid]="fieldError('purpose')" [attr.aria-invalid]="fieldError('purpose') ? true : null">
              <option value="" disabled>Odaberite vrstu uplate...</option>
              @for (o of purposeOptions(); track o.value) { <option [value]="o.value">{{ o.label }}</option> }
            </select>
            @if (fieldError('purpose'); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>

          <!-- installment (rent only) -->
          @if (purposeSig() === 'Rent') {
            <div class="field">
              <label for="rp-installment">Rata</label>
              <select id="rp-installment" formControlName="installmentId"
                      [class.is-invalid]="fieldError('installmentId')" [attr.aria-invalid]="fieldError('installmentId') ? true : null">
                <option [ngValue]="null" disabled>Odaberite ratu...</option>
                @for (i of openInstallments(); track i.id) { <option [ngValue]="i.id">{{ installmentLabel(i) }}</option> }
              </select>
              @if (fieldError('installmentId'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>
          }

          <!-- amount and currency -->
          <div class="grid2">
            <div class="field">
              <label for="rp-amount">Iznos ({{ payments().currencyCode }})</label>
              <input id="rp-amount" type="text" inputmode="decimal" formControlName="amount" placeholder="Npr. 650"
                     aria-describedby="rp-amount-hint"
                     [class.is-invalid]="fieldError('amount')" [attr.aria-invalid]="fieldError('amount') ? true : null" />
              @if (limit() !== null) { <small class="hint" id="rp-amount-hint">Preostalo za ovu stavku: {{ money(limit()!) }}</small> }
              @if (fieldError('amount'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>

            <div class="field">
              <label for="rp-currency">Plaćeno u valuti</label>
              <select id="rp-currency" formControlName="paidCurrencyId"
                      [class.is-invalid]="fieldError('paidCurrencyId')" [attr.aria-invalid]="fieldError('paidCurrencyId') ? true : null">
                <option [ngValue]="null" disabled>Odaberite valutu...</option>
                @for (c of currencies(); track c.id) { <option [ngValue]="c.id">{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</option> }
              </select>
              @if (currenciesError()) {
                <small class="error" role="alert">
                  Valute se nisu učitale.
                  <button type="button" class="text-btn" (click)="loadCurrencies()">Pokušaj ponovo</button>
                </small>
              } @else if (fieldError('paidCurrencyId'); as e) {
                <small class="error" role="alert">{{ e }}</small>
              }
            </div>
          </div>

          <!-- live conversion: shown only when the payment is made in another currency than the contract's -->
          @if (needsConversion()) {
            <div class="quote" aria-live="polite">
              @if (quoteBusy()) {
                <small>Računanje preračuna...</small>
              } @else if (quoteError(); as e) {
                <small class="error">{{ e }}</small>
               } @else if (quote(); as q) {
                  <strong>Plaća se: {{ formatMoney(q.paidAmount, q.paidCurrencyCode) }}</strong>
                  <small>
                    Kurs: 1 {{ q.originalCurrencyCode }} = {{ rate(q.appliedRate) }} {{ q.paidCurrencyCode }}
                    @if (q.rateValidFromUtc) { (važi od {{ stamp(q.rateValidFromUtc) }}) }.
                    Kurs važeći na dan uplate se čuva uz uplatu.
                  </small>
                  <details class="how">
                    <summary>Kako je izračunato</summary>
                    <ol class="steps">
                      @for (s of q.steps; track $index) { <li>{{ s }}</li> }
                    </ol>
                  </details>
                } @else {
                <small>Unesite iznos da vidite preračun.</small>
              }
            </div>
}
          

          <!-- date and method -->
          <div class="grid2">
            <div class="field">
              <label for="rp-date">Datum uplate</label>
              <input id="rp-date" type="date" formControlName="date" [max]="today"
                     [class.is-invalid]="fieldError('date')" [attr.aria-invalid]="fieldError('date') ? true : null" />
              @if (fieldError('date'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>

            <div class="field">
              <label for="rp-method">Način plaćanja</label>
              <select id="rp-method" formControlName="method">
                @for (o of methodOptions; track o.value) { <option [value]="o.value">{{ o.label }}</option> }
              </select>
            </div>
          </div>

          <!-- status: only the receiving side can record an already received payment -->
          @if (isReceiver()) {
            <fieldset class="field radios">
              <legend>Status uplate</legend>
              <label class="radio">
                <input type="radio" formControlName="status" value="Completed" />
                <span><b>Primljeno</b><small>Novac je primljen i uplata se odmah potvrđuje.</small></span>
              </label>
              <label class="radio">
                <input type="radio" formControlName="status" value="Pending" />
                <span><b>Na čekanju</b><small>Uplata je najavljena, ali još nije stigla.</small></span>
              </label>
            </fieldset>
          }

          <!-- note -->
          <div class="field">
            <label for="rp-note">
              Napomena
              <span class="opt">{{ purposeSig() === 'Other' ? 'obavezno' : 'opcionalno' }}</span>
            </label>
            <textarea id="rp-note" rows="3" formControlName="note"
                      [placeholder]="purposeSig() === 'Other' ? 'Za šta se plaća (npr. komunalije)' : 'Npr. broj transakcije ili dogovor'"
                      [class.is-invalid]="fieldError('note')" [attr.aria-invalid]="fieldError('note') ? true : null"></textarea>
            <div class="counter">{{ form.controls.note.value.length }} / 500</div>
            @if (fieldError('note'); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>
          @if (finalAmount(); as f) {
            <div class="review" aria-live="polite">
              <span class="review__label">Konačni iznos uplate</span>
              <strong>{{ f }}</strong>
              @if (needsConversion() && quote(); as q) {
                <small>Iznos ugovora {{ formatMoney(q.originalAmount, q.originalCurrencyCode) }}, preračunato kursom važećim na dan uplate.</small>
              } @else {
                <small>Bez preračuna: plaća se u valuti ugovora ({{ payments().currencyCode }}).</small>
              }
              <small>Pregledajte iznos prije slanja. Ako se kurs promijeni dok šaljete, uplata se ne snima dok je ne pregledate ponovo.</small>
            </div>
          }
          <div class="actions">
            <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
            <button type="submit" class="btn" [disabled]="submitDisabled()">{{ submitting() ? 'Čuvanje...' : submitLabel() }}</button>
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
    .summary span { color: #5d6b8a; }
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
    .opt { margin-left: 8px; padding: 2px 9px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 600; }
    .hint { display: block; margin-top: 6px; color: #5d6b8a; font-size: 13px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .counter { margin-top: 4px; text-align: right; color: #5d6b8a; font-size: 12px; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .note { margin: 0 0 4px; color: #5d6b8a; font-size: 13px; line-height: 1.5; }
    .note--top { margin-bottom: 16px; padding: 10px 12px; border-radius: 10px; background: #eef3fe; color: #1b47b0; }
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
    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } .grid2 { grid-template-columns: 1fr; gap: 0; } .actions { flex-direction: column-reverse; } .btn { width: 100%; } }
    .review { display: flex; flex-direction: column; gap: 3px; margin: 0 0 4px; padding: 12px 14px; border: 1px solid #2158d8; border-radius: 10px; background: #f4f7fd; }
.review__label { color: #5d6b8a; font-size: 12px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; }
.review strong { font-size: 22px; font-weight: 800; overflow-wrap: anywhere; }
.review small { color: #5d6b8a; font-size: 13px; line-height: 1.5; }
.how { margin-top: 6px; }
.how summary { cursor: pointer; padding: 6px 10px; border-radius: 8px; background: #fff; border: 1px solid #e3e8f3; font-size: 13px; font-weight: 600; }
.how summary:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
.steps { margin: 8px 0 0; padding-left: 20px; font-size: 13px; line-height: 1.6; color: #14213d; }
  `,
})
export class RecordPaymentDialogComponent implements OnInit {
  private readonly api = inject(TransactionService);
  private readonly currencyService = inject(CurrencyService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly payments = input.required<ContractPayments>();
  readonly deposit = input<number | null>(null);
  readonly presetInstallmentId = input<number | null>(null);

  readonly saved = output<RecordTransactionResult>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly today = todayIso();
  readonly methodOptions = METHOD_OPTIONS;
  readonly currencies = signal<Currency[]>([]);
  readonly currenciesError = signal(false);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  private readonly idempotencyKey = newIdempotencyKey();

  readonly purposeSig = signal<TransactionPurpose | ''>('');
  readonly installmentSig = signal<number | null>(null);
  readonly paidCurrencySig = signal<number | null>(null);

readonly amountSig = signal<number | null>(null);

private readonly requote$ = new Subject<void>();

  readonly isReceiver = computed(() => this.payments().isReceiver);
  readonly purposeOptions = computed(() =>
    availablePurposes(this.payments(), this.deposit()).map((value) => ({ value, label: PURPOSE_LABELS[value] })),
  );
  readonly openInstallments = computed(() =>
    this.payments().installments.filter((i) => i.status === 'Unpaid' && i.remaining > 0),
  );
  readonly contractCurrencyId = computed(
    () => this.currencies().find((c) => c.code === this.payments().currencyCode)?.id ?? null,
  );
  readonly needsConversion = computed(() => {
    const contract = this.contractCurrencyId();
    const paid = this.paidCurrencySig();
    return contract !== null && paid !== null && paid !== contract;
  });
  readonly limit = computed(() =>
    remainingFor(this.purposeSig(), this.payments(), this.installmentSig(), this.deposit()),
  );
  readonly finalAmount = computed(() => {
    if (this.needsConversion()) {
      const q = this.quote();
      return q ? formatMoney(q.paidAmount, q.paidCurrencyCode) : null;
    }
    const n = this.amountSig();
    return n !== null ? formatMoney(n, this.payments().currencyCode) : null;
  });

  readonly quote = signal<PaymentQuote | null>(null);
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
    purpose: new FormControl<TransactionPurpose | ''>('', { nonNullable: true, validators: [Validators.required] }),
    installmentId: new FormControl<number | null>(null),
    amount: new FormControl('', {
      nonNullable: true,
      validators: [moneyValidator({ required: true, allowZero: false }), this.limitValidator()],
    }),
    paidCurrencyId: new FormControl<number | null>(null, { validators: [Validators.required] }),
    date: new FormControl(todayIso(), { nonNullable: true, validators: [Validators.required, notInFuture(todayIso())] }),
    method: new FormControl<PaymentMethod>('BankTransfer', { nonNullable: true }),
    status: new FormControl<'Completed' | 'Pending'>('Completed', { nonNullable: true }),
    note: new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] }),
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });

    const c = this.form.controls;

    c.purpose.valueChanges.pipe(takeUntilDestroyed()).subscribe((p) => this.onPurposeChanged(p));
    c.installmentId.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      this.installmentSig.set(id);
      this.applyDefaultAmount();
    });
    c.paidCurrencyId.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => this.paidCurrencySig.set(id));

    c.amount.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.amountSig.set(this.validAmount()));

    merge(c.amount.valueChanges, c.paidCurrencyId.valueChanges, c.date.valueChanges, this.requote$)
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

    afterNextRender(() =>
      (this.host.nativeElement.querySelector('#rp-purpose') as HTMLElement | null)?.focus(),
    );
  }

  ngOnInit(): void {
    const preset = this.presetInstallmentId();
    const first = preset !== null ? 'Rent' : (this.purposeOptions()[0]?.value ?? '');

    this.form.controls.purpose.setValue(first);
    if (preset !== null && this.openInstallments().some((i) => i.id === preset)) {
      this.form.controls.installmentId.setValue(preset);
    }
    this.loadCurrencies();
  }

  loadCurrencies(): void {
    this.currenciesError.set(false);
    this.currencyService.getAll().subscribe({
      next: (list) => {
        this.currencies.set(list);

        const control = this.form.controls.paidCurrencyId;
        if (control.value === null) control.setValue(this.contractCurrencyId());
      },
      error: () => this.currenciesError.set(true),
    });
  }

  private onPurposeChanged(purpose: TransactionPurpose | ''): void {
    this.purposeSig.set(purpose);
    const c = this.form.controls;

    c.installmentId.setValidators(purpose === 'Rent' ? [Validators.required] : []);
    c.note.setValidators(purpose === 'Other' ? [notBlank, Validators.maxLength(500)] : [Validators.maxLength(500)]);

    c.installmentId.setValue(purpose === 'Rent' ? (c.installmentId.value ?? this.openInstallments()[0]?.id ?? null) : null);

    c.installmentId.updateValueAndValidity({ emitEvent: false });
    c.note.updateValueAndValidity({ emitEvent: false });
    this.applyDefaultAmount();
  }

  private applyDefaultAmount(): void {
    const amount = this.form.controls.amount;

    if (!amount.dirty) {
      const limit = this.limit();
      amount.setValue(limit !== null && limit > 0 ? String(limit) : '');
    }
    amount.updateValueAndValidity({ emitEvent: false }); 
  }

  private limitValidator(): ValidatorFn {
    return (c: AbstractControl): ValidationErrors | null => {
      const n = parseDecimal(c.value);
      if (n === null || Number.isNaN(n) || n <= 0) return null; 
      return exceedsLimit(n, this.limit()) ? { exceeds: true } : null;
    };
  }

  private quoteRequest() {
    if (!this.needsConversion()) return null;

    const f = this.form.controls;
    const amount = parseDecimal(f.amount.value);
    const errors = f.amount.errors;

    if (amount === null || Number.isNaN(amount) || amount <= 0 || errors?.['decimals'] || errors?.['max'] || f.date.invalid) {
      return null;
    }

    return {
      contractId: this.payments().contractId,
      amount,
      paidCurrencyId: f.paidCurrencyId.value as number,
      paymentDate: f.date.value,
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
    const items = Array.from(this.host.nativeElement.querySelectorAll(FOCUSABLE)) as HTMLElement[];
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
      case 'purpose':
        return c.errors?.['required'] ? 'Odaberite vrstu uplate.' : null;
      case 'installmentId':
        return c.errors?.['required'] ? 'Odaberite ratu.' : null;
      case 'amount':
        if (c.errors?.['required']) return 'Unesite iznos.';
        if (c.errors?.['number']) return 'Unesite ispravan iznos.';
        if (c.errors?.['decimals']) return 'Najviše dvije decimale.';
        if (c.errors?.['positive']) return 'Iznos mora biti veći od nule.';
        if (c.errors?.['max']) return 'Iznos je prevelik.';
        if (c.errors?.['exceeds']) return `Iznos je veći od preostalog (${this.money(this.limit() ?? 0)}).`;
        return null;
      case 'paidCurrencyId':
        return c.errors?.['required'] ? 'Odaberite valutu.' : null;
      case 'date':
        if (c.errors?.['required']) return 'Unesite datum uplate.';
        if (c.errors?.['future']) return 'Datum uplate ne može biti u budućnosti.';
        return null;
      case 'note':
        if (c.errors?.['required']) return 'Za ovu vrstu uplate unesite napomenu (za šta se plaća).';
        if (c.errors?.['maxlength']) return 'Najviše 500 znakova.';
        return null;
    }
  }

  submitLabel(): string {
  const base = this.isReceiver() && this.form.controls.status.value === 'Completed' ? 'Evidentiraj uplatu' : 'Prijavi uplatu';
  const final = this.finalAmount();
  return final ? `${base} · ${final}` : base;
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
  const purpose = v.purpose as TransactionPurpose;
  const amount = parseDecimal(v.amount) as number;

  this.submitting.set(true);
  this.api
    .record({
      contractId: this.payments().contractId,
      purpose,
      installmentId: purpose === 'Rent' ? v.installmentId : null,
      amount,
      paidCurrencyId: v.paidCurrencyId,
      paymentDate: v.date,
      method: v.method,
      status: this.isReceiver() ? v.status : null,
      note: v.note.trim() || null,
      idempotencyKey: this.idempotencyKey,
      expectedPaidAmount: reviewedPaidAmount(!this.needsConversion(), amount, this.quote()),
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

    if (err.status === 404 || err.status === 409) this.stale.emit();
    if (err.status === 409) this.requote$.next();
    this.focusFirstInvalid();
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    const fromServer = err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 404) return 'Ugovor više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Podaci su u međuvremenu izmijenjeni. Osvježeno je novo stanje, pokušajte ponovo.';
    return fromServer ?? 'Evidentiranje nije uspjelo. Pokušajte ponovo.';
  }

  private focusFirstInvalid(): void {
    setTimeout(() => (this.host.nativeElement.querySelector('[aria-invalid="true"]') as HTMLElement | null)?.focus());
  }

  money(amount: number): string {
    return formatMoney(amount, this.payments().currencyCode);
  }

  formatMoney(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  rate(value: number): string {
    return formatRate(value);
  }

  stamp(value: string): string {
    return formatTimestamp(value);
  }

  installmentLabel(i: Installment): string {
    const late = i.isOverdue ? ' · dospjelo' : '';
    return `${formatDateOnly(i.dueDate)} · preostalo ${this.money(i.remaining)} od ${this.money(i.amount)}${late}`;
  }
  private validAmount(): number | null {
    const control = this.form.controls.amount;
    const n = parseDecimal(control.value);
    return control.valid && n !== null && !Number.isNaN(n) && n > 0 ? n : null;
  }
}