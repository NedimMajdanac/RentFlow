import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, afterNextRender, inject, input, output, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { extractFieldErrors } from '../../../core/http/api-error';
import { todayIso } from '../../../core/utils/date-utils';
import { CompleteSaleResult } from '../sale.models';
import { SaleService } from '../services/sale.service';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

const notInFuture = (today: string): ValidatorFn => (c: AbstractControl): ValidationErrors | null =>
  c.value && String(c.value) > today ? { future: true } : null;

@Component({
  selector: 'app-complete-sale-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="close()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="cs-title" aria-describedby="cs-warn"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="cs-title">Evidentiranje prodaje</h2>
          <p class="summary">
            <strong>{{ title() }}</strong>
            <span>Dogovorena cijena: <b>{{ priceText() }}</b></span>
            <span>Kupac: {{ buyerName() }}</span>
          </p>
        </header>

        <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          <div class="field">
            <label for="cs-date">Datum transakcije</label>
            <input id="cs-date" type="date" formControlName="date" [max]="today" aria-describedby="cs-date-hint"
                   [class.is-invalid]="dateError()" [attr.aria-invalid]="dateError() ? true : null" />
            <small class="hint" id="cs-date-hint">Dan kada je nekretnina predana kupcu i prodaja realizovana.</small>
            @if (dateError(); as e) { <small class="error" role="alert">{{ e }}</small> }
          </div>

          <p class="warn" id="cs-warn">
            Evidentiranjem se prodaja završava: oglas postaje <strong>prodan</strong>, a nekretnina se više ne može obrisati niti ponovo oglasiti.
            Ovo se ne može poništiti.
          </p>

          <div class="actions">
            <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
            <button type="submit" class="btn" [disabled]="submitting()">{{ submitting() ? 'Evidentiranje...' : 'Evidentiraj prodaju' }}</button>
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
    .dialog { width: 100%; max-width: 500px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .summary { display: flex; flex-direction: column; gap: 3px; margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .summary strong { overflow-wrap: anywhere; }
    .summary span { color: #5d6b8a; }
    .summary b { color: #14213d; }
    form { margin-top: 18px; }
    .field { margin-bottom: 16px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    input { width: 100%; height: 44px; padding: 0 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    input:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .hint { display: block; margin-top: 6px; color: #5d6b8a; font-size: 13px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .warn { padding: 12px 14px; border-radius: 10px; background: #fff7e6; color: #8a5a00; font-size: 13px; line-height: 1.55; }
    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } .actions { flex-direction: column-reverse; } .btn { width: 100%; } }
  `,
})
export class CompleteSaleDialogComponent {
  private readonly api = inject(SaleService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly saleId = input.required<number>();
  readonly title = input.required<string>();
  readonly priceText = input.required<string>();
  readonly buyerName = input.required<string>();

  readonly completed = output<CompleteSaleResult>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly today = todayIso();
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly form = new FormGroup({
    date: new FormControl(this.today, { nonNullable: true, validators: [Validators.required, notInFuture(this.today)] }),
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); // give the focus back to the button that opened the dialog
    });
    afterNextRender(() => (this.host.nativeElement.querySelector('#cs-date') as HTMLElement | null)?.focus());
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  close(): void {
    if (!this.submitting()) this.closed.emit();
  }

  trapTab(event: KeyboardEvent): void {
    if (event.key !== 'Tab') return;
    const items = Array.from((this.host.nativeElement as HTMLElement).querySelectorAll(FOCUSABLE)) as HTMLElement[];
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

  dateError(): string | null {
    const c = this.form.controls.date;
    if (!(c.touched || c.dirty)) return null;
    if (c.errors?.['server']) return c.errors['server'];
    if (c.errors?.['required']) return 'Unesite datum transakcije.';
    if (c.errors?.['future']) return 'Datum transakcije ne može biti u budućnosti.';
    return null;
  }

  submit(): void {
    if (this.submitting()) return;
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      setTimeout(() => (this.host.nativeElement.querySelector('[aria-invalid="true"]') as HTMLElement | null)?.focus());
      return;
    }

    this.submitting.set(true);
    this.api.complete(this.saleId(), this.form.controls.date.value).subscribe({
      next: (res) => {
        this.submitting.set(false);
        this.completed.emit(res);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.handleError(err);
      },
    });
  }

  private handleError(err: HttpErrorResponse): void {
    const fields = extractFieldErrors(err);
    const dateMessage = fields['transactionDate']?.[0];

    if (dateMessage) {
      this.form.controls.date.setErrors({ server: dateMessage });
      this.form.controls.date.markAsTouched();
    }

    const rest = Object.entries(fields)
      .filter(([key]) => key !== 'transactionDate')
      .flatMap(([, messages]) => messages);

    if (rest.length) this.error.set(rest.join(' '));
    else if (!dateMessage) this.error.set(this.messageFor(err));

    if (err.status === 400 || err.status === 404 || err.status === 409) this.stale.emit();
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    const fromServer = err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 404) return 'Prodaja više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Prodaja je u međuvremenu izmijenjena ili nekretnina ima drugi proces u toku.';
    return fromServer ?? 'Evidentiranje nije uspjelo. Pokušajte ponovo.';
  }
}