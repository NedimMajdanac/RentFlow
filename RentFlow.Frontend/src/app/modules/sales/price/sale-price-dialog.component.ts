import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { map } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { moneyValidator } from '../../properties/shared/form-validators';
import { parseDecimal } from '../../properties/wizard/shared/parse-number';
import { SaleInitial } from '../sale.models';
import { SaleService } from '../services/sale.service';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

const SERVER_FIELDS: Record<string, 'price' | 'currencyId'> = { price: 'price', currencyId: 'currencyId' };

type Field = 'price' | 'currencyId';

@Component({
  selector: 'app-sale-price-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="onOverlayClick()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="sp-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="sp-title">{{ mode() === 'create' ? 'Dogovor o kupoprodaji' : 'Dogovorena cijena' }}</h2>
          <p class="summary"><strong>{{ title() }}</strong><span>{{ otherPartyLabel() }}</span></p>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          @if (mode() === 'create') {
            <p class="note note--top">Cijena je preuzeta iz oglasa. Ako je oglas „po dogovoru“, možete upisati dogovorenu cijenu.</p>
          }

          <div class="grid2">
            <div class="field">
              <label for="sp-price">Dogovorena cijena</label>
              <input id="sp-price" type="text" inputmode="decimal" formControlName="price" placeholder="Npr. 180000"
                     aria-describedby="sp-price-hint"
                     [class.is-invalid]="fieldError('price')" [attr.aria-invalid]="fieldError('price') ? true : null" />
              @if (listingPriceText()) { <small class="hint" id="sp-price-hint">Cijena u oglasu: {{ listingPriceText() }}</small> }
              @if (fieldError('price'); as e) { <small class="error" role="alert">{{ e }}</small> }
            </div>

            <div class="field">
              <label for="sp-currency">Valuta</label>
              <select id="sp-currency" formControlName="currencyId"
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

          <p class="note">
            {{ mode() === 'create'
              ? 'Dogovor se kreira kao priprema. Kad se ugovor potpiše, potvrdite potpisivanje, a nakon predaje nekretnine evidentirajte datum transakcije.'
              : 'Cijena se može mijenjati samo dok je dogovor u pripremi.' }}
          </p>

          <div class="actions">
            <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
            <button type="submit" class="btn" [disabled]="submitting()">
              {{ submitting() ? 'Čuvanje...' : mode() === 'create' ? 'Sačuvaj dogovor' : 'Sačuvaj promjene' }}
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
    .dialog { width: 100%; max-width: 520px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .summary { display: flex; flex-direction: column; gap: 2px; margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .summary strong { overflow-wrap: anywhere; }
    .summary span { color: #5d6b8a; }
    form { margin-top: 18px; }
    .grid2 { display: grid; grid-template-columns: 1.4fr 1fr; gap: 14px; }
    .field { margin-bottom: 16px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    input, select { width: 100%; height: 44px; padding: 0 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    select { padding-right: 36px; cursor: pointer; appearance: none; background: #fff url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'%3E%3Cpath d='M1 1l5 5 5-5' fill='none' stroke='%2314213d' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'/%3E%3C/svg%3E") no-repeat right 14px center; }
    input:focus, select:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .hint { display: block; margin-top: 6px; color: #5d6b8a; font-size: 13px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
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
export class SalePriceDialogComponent implements OnInit {
  private readonly api = inject(SaleService);
  private readonly currencyService = inject(CurrencyService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly mode = input.required<'create' | 'edit'>();
  readonly requestId = input<number | null>(null);
  readonly saleId = input<number | null>(null);
  readonly title = input.required<string>();
  readonly otherPartyLabel = input.required<string>();
  readonly initial = input.required<SaleInitial>();
  readonly listingPriceText = input<string>('');

  readonly saved = output<number>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly currencies = signal<Currency[]>([]);
  readonly currenciesError = signal(false);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = new FormGroup({
    price: new FormControl('', { nonNullable: true, validators: [moneyValidator({ required: true, allowZero: false })] }),
    currencyId: new FormControl<number | null>(null, { validators: [Validators.required] }),
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); // give the focus back to the button that opened the dialog
    });
    afterNextRender(() => (this.host.nativeElement.querySelector('#sp-price') as HTMLElement | null)?.focus());
  }

  ngOnInit(): void {
    const i = this.initial();
    this.form.patchValue({ price: i.price, currencyId: i.currencyId }, { emitEvent: false });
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

  // ---------- closing and keyboard ----------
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

  // ---------- messages ----------
  fieldError(name: Field): string | null {
    const c = this.form.controls[name];
    if (!(c.touched || c.dirty)) return null;
    if (c.errors?.['server']) return c.errors['server'];

    if (name === 'price') {
      if (c.errors?.['required']) return 'Unesite dogovorenu cijenu.';
      if (c.errors?.['number']) return 'Unesite ispravan iznos.';
      if (c.errors?.['decimals']) return 'Najviše dvije decimale.';
      if (c.errors?.['positive']) return 'Cijena mora biti veća od nule.';
      if (c.errors?.['max']) return 'Iznos je prevelik.';
      return null;
    }
    return c.errors?.['required'] ? 'Odaberite valutu.' : null;
  }

  // ---------- submit ----------
  submit(): void {
    if (this.submitting()) return;
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.focusFirstInvalid();
      return;
    }

    const v = this.form.getRawValue();
    const terms = { price: parseDecimal(v.price) as number, currencyId: v.currencyId as number };

    const call$ =
      this.mode() === 'create'
        ? this.api.create({ requestId: this.requestId()!, ...terms }).pipe(map((r) => r.id))
        : this.api.update(this.saleId()!, terms).pipe(map(() => this.saleId()!));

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
    if (err.status === 404) return 'Zahtjev ili prodaja više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Dogovor trenutno nije moguće sačuvati. Za zahtjev je možda već evidentirana prodaja ili nekretnina ima drugi proces u toku.';
    return fromServer ?? 'Čuvanje nije uspjelo. Pokušajte ponovo.';
  }

  private focusFirstInvalid(): void {
    setTimeout(() => (this.host.nativeElement.querySelector('[aria-invalid="true"]') as HTMLElement | null)?.focus());
  }
}