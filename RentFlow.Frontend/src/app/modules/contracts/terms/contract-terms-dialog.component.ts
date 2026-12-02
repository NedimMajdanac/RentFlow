import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { map } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { daysBetween, monthsBetween, plural, todayIso } from '../../../core/utils/date-utils';
import { moneyValidator } from '../../properties/shared/form-validators';
import { parseDecimal, toNumberOrNull } from '../../properties/wizard/shared/parse-number';
import { TermsInitial } from '../contract.models';
import { ContractService } from '../services/contract.service';

const MIN_DAYS = 7;               
const MAX_DAYS = 3650;
const MAX_DEPOSIT_MONTHS = 12;
const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

const SERVER_FIELDS: Record<string, 'start' | 'end' | 'amount' | 'currencyId' | 'deposit'> = {
  startDate: 'start',
  endDate: 'end',
  amount: 'amount',
  currencyId: 'currencyId',
  deposit: 'deposit',
};

type Field = 'start' | 'end' | 'amount' | 'currencyId' | 'deposit';

const termsValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const errors: ValidationErrors = {};

  const start = group.get('start')?.value as string;
  const end = group.get('end')?.value as string;
  if (start && end) {
    const days = daysBetween(start, end);
    if (days <= 0) errors['endBeforeStart'] = true;
    else if (days < MIN_DAYS) errors['tooShort'] = true;
    else if (days > MAX_DAYS) errors['tooLong'] = true;
  }

  const amount = parseDecimal(group.get('amount')?.value);
  const deposit = parseDecimal(group.get('deposit')?.value);
  if (amount !== null && deposit !== null && !Number.isNaN(amount) && !Number.isNaN(deposit)
      && amount > 0 && deposit > amount * MAX_DEPOSIT_MONTHS) {
    errors['depositTooHigh'] = true;
  }

  return Object.keys(errors).length ? errors : null;
};

const notInPast = (today: string): ValidatorFn => (c: AbstractControl): ValidationErrors | null =>
  c.value && String(c.value) < today ? { past: true } : null;

@Component({
  selector: 'app-contract-terms-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="onOverlayClick()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="ct-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="ct-title">{{ mode() === 'create' ? 'Ugovor o najmu' : 'Uslovi najma' }}</h2>
          <p class="summary"><strong>{{ title() }}</strong><span>{{ otherPartyLabel() }}</span></p>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          @if (mode() === 'create') {
            <p class="note note--top">Uslovi su preuzeti iz zahtjeva i oglasa. Možete ih izmijeniti prije kreiranja.</p>
          }

          <div class="grid2">
            <div class="field">
              <label for="ct-start">Početak najma</label>
              <input id="ct-start" type="date" formControlName="start" [min]="today"
                     [class.is-invalid]="fieldError('start')" [attr.aria-invalid]="fieldError('start') ? true : null" />
              @if (fieldError('start'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>
            <div class="field">
              <label for="ct-end">Kraj najma</label>
              <input id="ct-end" type="date" formControlName="end" [min]="form.controls.start.value || today"
                     [class.is-invalid]="fieldError('end')" [attr.aria-invalid]="fieldError('end') ? true : null" />
              @if (fieldError('end'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>
          </div>
          @if (duration()) { <p class="duration">{{ duration() }}</p> }

          <div class="grid2">
            <div class="field">
              <label for="ct-amount">Mjesečna najamnina</label>
              <input id="ct-amount" type="text" inputmode="decimal" formControlName="amount" placeholder="Npr. 650"
                     [class.is-invalid]="fieldError('amount')" [attr.aria-invalid]="fieldError('amount') ? true : null" />
              @if (fieldError('amount'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>
            <div class="field">
              <label for="ct-currency">Valuta</label>
              <select id="ct-currency" formControlName="currencyId"
                      [class.is-invalid]="fieldError('currencyId')" [attr.aria-invalid]="fieldError('currencyId') ? true : null">
                <option [ngValue]="null">Odaberite valutu...</option>
                @for (c of currencies(); track c.id) { <option [ngValue]="c.id">{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</option> }
              </select>
              @if (currenciesError()) {
                <small class="error" role="alert">
                  Valute se nisu učitale.
                  <button type="button" class="text-btn" (click)="loadCurrencies()">Pokušaj ponovo</button>
                </small>
              } @else if (fieldError('currencyId'); as e) {
                <small class="error" role="alert">{{ e }}</small>
              }
            </div>
          </div>

          <div class="field">
            <label for="ct-deposit">Depozit <span class="opt">opcionalno</span></label>
            <input id="ct-deposit" type="text" inputmode="decimal" formControlName="deposit" aria-describedby="ct-deposit-hint"
                   [placeholder]="mode() === 'create' ? 'Prema oglasu' : 'Bez depozita'"
                   [class.is-invalid]="fieldError('deposit')" [attr.aria-invalid]="fieldError('deposit') ? true : null" />
            <small class="hint" id="ct-deposit-hint">
              {{ mode() === 'create'
                ? 'Ako ostavite prazno, uzima se depozit iz oglasa. Najviše 12 najamnina.'
                : 'Ako ostavite prazno, ugovor je bez depozita. Najviše 12 najamnina.' }}
            </small>
            @if (fieldError('deposit'); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>

          <p class="note">
            {{ mode() === 'create'
              ? 'Ugovor se kreira kao nacrt. Aktivirate ga kad se obje strane dogovore.'
              : 'Uslovi se mogu mijenjati samo dok je ugovor u pripremi.' }}
          </p>

          <div class="actions">
            <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
            <button type="submit" class="btn" [disabled]="submitting()">
              {{ submitting() ? 'Čuvanje...' : mode() === 'create' ? 'Napravi ugovor' : 'Sačuvaj promjene' }}
            </button>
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
    .summary span { color: #5d6b8a; }
    form { margin-top: 18px; }
    .grid2 { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
    .field { margin-bottom: 16px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    input, select { width: 100%; height: 44px; padding: 0 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    select { padding-right: 36px; cursor: pointer; appearance: none; background: #fff url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'%3E%3Cpath d='M1 1l5 5 5-5' fill='none' stroke='%2314213d' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'/%3E%3C/svg%3E") no-repeat right 14px center; }
    input:focus, select:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .opt { margin-left: 8px; padding: 2px 9px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 600; }
    .hint { display: block; margin-top: 6px; color: #5d6b8a; font-size: 13px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .duration { margin: -6px 0 16px; color: #1b47b0; font-size: 14px; font-weight: 600; }
    .note { margin: 0 0 4px; color: #5d6b8a; font-size: 13px; line-height: 1.5; }
    .note--top { margin-bottom: 16px; padding: 10px 12px; border-radius: 10px; background: #eef3fe; color: #1b47b0; }
    .text-btn { padding: 0; border: 0; background: none; color: #2158d8; font: inherit; font-size: 13px; font-weight: 600; cursor: pointer; }
    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } .grid2 { grid-template-columns: 1fr; gap: 0; } .actions { flex-direction: column-reverse; } .btn { width: 100%; } }
  `,
})
export class ContractTermsDialogComponent implements OnInit {
  private readonly api = inject(ContractService);
  private readonly currencyService = inject(CurrencyService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly mode = input.required<'create' | 'edit'>();
  readonly requestId = input<number | null>(null);
  readonly contractId = input<number | null>(null);
  readonly title = input.required<string>();
  readonly otherPartyLabel = input.required<string>();
  readonly initial = input.required<TermsInitial>();

  readonly saved = output<number>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly today = todayIso();
  readonly currencies = signal<Currency[]>([]);
  readonly currenciesError = signal(false);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly duration = signal('');

  readonly form = new FormGroup(
    {
      start: new FormControl('', { nonNullable: true, validators: [Validators.required, notInPast(this.today)] }),
      end: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
      amount: new FormControl('', { nonNullable: true, validators: [moneyValidator({ required: true, allowZero: false })] }),
      currencyId: new FormControl<number | null>(null, { validators: [Validators.required] }),
      deposit: new FormControl('', { nonNullable: true, validators: [moneyValidator({ required: false, allowZero: true })] }),
    },
    { validators: [termsValidator] },
  );

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });

    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.updateDuration());
    afterNextRender(() => (this.host.nativeElement.querySelector('#ct-start') as HTMLElement | null)?.focus());
  }

  ngOnInit(): void {
    const i = this.initial();
    this.form.patchValue(
      { start: i.start, end: i.end, amount: i.amount, deposit: i.deposit, currencyId: i.currencyId },
      { emitEvent: false },
    );
    this.updateDuration();
    this.loadCurrencies();
  }

  loadCurrencies(): void {
    this.currenciesError.set(false);
    this.currencyService.getAll().subscribe({
      next: (list) => {
        this.currencies.set(list);

        const control = this.form.controls.currencyId;
        if (control.value === null && list.length) {
          const code = this.initial().currencyCode;
          control.setValue((list.find((c) => c.code === code) ?? list.find((c) => c.code === 'BAM') ?? list[0]).id, {
            emitEvent: false,
          });
        }
      },
      error: () => this.currenciesError.set(true),
    });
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

  fieldError(name: Field): string | null {
    const c = this.form.controls[name];
    if (!(c.touched || c.dirty)) return null;
    if (c.errors?.['server']) return c.errors['server'];

    const group = this.form.errors;
    switch (name) {
      case 'start':
        if (c.errors?.['required']) return 'Unesite početak najma.';
        if (c.errors?.['past']) return 'Početak najma ne može biti u prošlosti.';
        return null;
      case 'end':
        if (c.errors?.['required']) return 'Unesite kraj najma.';
        if (group?.['endBeforeStart']) return 'Kraj najma mora biti poslije početka.';
        if (group?.['tooShort']) return `Najam mora trajati najmanje ${MIN_DAYS} dana.`;
        if (group?.['tooLong']) return 'Najam može trajati najviše 10 godina.';
        return null;
      case 'amount':
        if (c.errors?.['required']) return 'Unesite najamninu.';
        if (c.errors?.['number']) return 'Unesite ispravan iznos.';
        if (c.errors?.['decimals']) return 'Najviše dvije decimale.';
        if (c.errors?.['positive']) return 'Najamnina mora biti veća od nule.';
        if (c.errors?.['max']) return 'Iznos je prevelik.';
        return null;
      case 'currencyId':
        return c.errors?.['required'] ? 'Odaberite valutu.' : null;
      case 'deposit':
        if (c.errors?.['number']) return 'Unesite ispravan iznos.';
        if (c.errors?.['decimals']) return 'Najviše dvije decimale.';
        if (c.errors?.['max']) return 'Iznos je prevelik.';
        if (group?.['depositTooHigh']) return `Depozit ne može biti veći od ${MAX_DEPOSIT_MONTHS} najamnina.`;
        return null;
    }
  }

  private updateDuration(): void {
    const { start, end } = this.form.getRawValue();
    if (!start || !end) return this.duration.set('');

    const days = daysBetween(start, end);
    if (days < MIN_DAYS || days > MAX_DAYS) return this.duration.set('');

    const months = monthsBetween(start, end);
    this.duration.set(
      `Trajanje: ${days} ${plural(days, 'dan', 'dana', 'dana')} (${months} ${plural(months, 'mjesec', 'mjeseca', 'mjeseci')})`,
    );
  }

  submit(): void {
    if (this.submitting()) return;
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const v = this.form.getRawValue();
    const terms = {
      startDate: v.start,
      endDate: v.end,
      amount: parseDecimal(v.amount) as number,
      currencyId: v.currencyId as number,
      deposit: toNumberOrNull(v.deposit), 
    };

    const call$ =
      this.mode() === 'create'
        ? this.api.create({ requestId: this.requestId()!, ...terms }).pipe(map((r) => r.id))
        : this.api.update(this.contractId()!, terms).pipe(map(() => this.contractId()!));

    this.submitting.set(true);
    call$.subscribe({
      next: (id) => {
        this.submitting.set(false);
        this.saved.emit(id);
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
    this.focusFirstInvalid();
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    const fromServer = err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 404) return 'Zahtjev ili ugovor više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Ugovor trenutno nije moguće sačuvati. Period se možda preklapa s drugim ugovorom ili ugovor već postoji.';
    return fromServer ?? 'Čuvanje nije uspjelo. Pokušajte ponovo.';
  }

  private focusFirstInvalid(): void {
    setTimeout(() => (this.host.nativeElement.querySelector('[aria-invalid="true"]') as HTMLElement | null)?.focus());
  }
}