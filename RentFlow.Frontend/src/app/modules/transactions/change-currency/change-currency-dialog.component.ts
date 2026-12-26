import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { Currency, CurrencyService } from '../../../core/services/currency.service';
import { formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { TransactionService } from '../services/transaction.service';
import { pickInitialCurrency, rateLine } from '../shared/currency-change';
import { PURPOSE_LABELS } from '../shared/transaction-labels';
import { ChangeCurrencyResult, CurrencyChangePreview, CurrentConversion, TransactionItem } from '../transaction.models';

const FOCUSABLE = 'a[href], button:not([disabled]), summary, input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

@Component({
  selector: 'app-change-currency-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="onOverlayClick()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="cc-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="cc-title">Promjena valute uplate</h2>
          <p class="summary">
            <strong>{{ purposeLabel() }}: {{ money(payment().originalAmount, payment().originalCurrencyCode) }}</strong>
            <span>{{ payment().propertyTitle }} · {{ payment().documentNumber }}</span>
            <span>Uplata od {{ date(payment().paymentDate) }}: kurs se računa za taj dan</span>
          </p>
        </header>

        <p class="note note--top">
          Promjena je moguća dok uplata čeka potvrdu. Iznos ugovora ostaje isti, mijenja se samo valuta u kojoj se plaća.
          Svaka promjena se bilježi u historiji uplate.
        </p>

        @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

        <!-- currency -->
        <div class="field">
          <label for="cc-currency">Plaćeno u valuti</label>
          <select id="cc-currency" [formControl]="currencyCtl">
            <option [ngValue]="null" disabled>Odaberite valutu...</option>
            @for (c of currencies(); track c.id) { <option [ngValue]="c.id">{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</option> }
          </select>
          @if (currenciesError()) {
            <small class="error" role="alert">
              Valute se nisu učitale.
              <button type="button" class="text-btn" (click)="loadCurrencies()">Pokušaj ponovo</button>
            </small>
          }
        </div>

        <!-- the converted amount, shown before anything is changed -->
        <div class="preview" aria-live="polite">
          @if (previewBusy()) {
            <small>Računanje preračuna...</small>
          } @else if (previewError(); as e) {
            <small class="error">{{ e }}</small>
          } @else if (preview(); as p) {
            @if (!p.canChange) {
              <div class="alert" role="alert">{{ p.cannotChangeReason }}</div>
            } @else if (!p.isChange) {
              <small>Ta valuta je već odabrana za ovu uplatu. Odaberite drugu da vidite preračun.</small>
            } @else if (p.proposed; as q) {
              <div class="compare">
                <div class="col">
                  <span class="col__label">Sada</span>
                  <strong>{{ money(p.current.paidAmount, p.current.paidCurrencyCode) }}</strong>
                  <small>{{ currentRateText(p.current) }}</small>
                </div>
                <span class="arrow" aria-hidden="true">→</span>
                <div class="col col--new">
                  <span class="col__label">Poslije promjene</span>
                  <strong>{{ money(q.paidAmount, q.paidCurrencyCode) }}</strong>
                  <small>{{ proposedRateText(q.appliedRate, q.paidCurrencyCode) }}</small>
                </div>
              </div>

              @if (q.rateValidFromUtc) { <small class="muted">Kurs važi od {{ stamp(q.rateValidFromUtc) }}.</small> }

              <details class="how">
                <summary>Kako je izračunato</summary>
                <ol class="steps">
                  @for (s of q.steps; track $index) { <li>{{ s }}</li> }
                </ol>
              </details>
            }
          }
        </div>

        <!-- note -->
        <div class="field">
          <label for="cc-note">Napomena <span class="opt">opcionalno</span></label>
          <textarea id="cc-note" rows="2" [formControl]="note" placeholder="Npr. dogovoreno plaćanje u eurima"
                    [class.is-invalid]="note.invalid"></textarea>
          <div class="counter">{{ note.value.length }} / 500</div>
          @if (note.invalid) { <small class="error" role="alert">Najviše 500 znakova.</small> }
        </div>

        <div class="actions">
          <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">Odustani</button>
          <button type="button" class="btn" (click)="submit()" [disabled]="!canSubmit() || note.invalid">
            {{ submitting() ? 'Čuvanje...' : 'Promijeni valutu' }}
          </button>
        </div>
      </div>
    </div>
  `,
  styles: `
    :host { color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, p, ol { margin: 0; }
    .overlay { position: fixed; inset: 0; z-index: 310; display: grid; place-items: start center; padding: 32px 16px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 560px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .summary { display: flex; flex-direction: column; gap: 2px; margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .summary strong, .summary span { overflow-wrap: anywhere; }
    .summary span { color: #5d6b8a; }
    .note { margin: 0 0 16px; color: #5d6b8a; font-size: 13px; line-height: 1.5; }
    .note--top { margin-top: 16px; padding: 10px 12px; border-radius: 10px; background: #eef3fe; color: #1b47b0; }
    .alert { margin-bottom: 16px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .field { margin-bottom: 16px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    select, textarea { width: 100%; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    select { height: 44px; padding: 0 36px 0 12px; cursor: pointer; appearance: none; background: #fff url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='12' height='8' viewBox='0 0 12 8'%3E%3Cpath d='M1 1l5 5 5-5' fill='none' stroke='%2314213d' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'/%3E%3C/svg%3E") no-repeat right 14px center; }
    textarea { padding: 12px; line-height: 1.5; resize: vertical; }
    select:focus, textarea:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .opt { margin-left: 8px; padding: 2px 9px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 600; }
    .counter { margin-top: 4px; text-align: right; color: #5d6b8a; font-size: 12px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .muted { display: block; margin-top: 8px; color: #5d6b8a; font-size: 13px; }
    .text-btn { padding: 0; border: 0; background: none; color: #2158d8; font: inherit; font-size: 13px; font-weight: 600; cursor: pointer; }

    .preview { margin: 0 0 16px; padding: 12px 14px; border-radius: 10px; background: #f9fafe; min-height: 48px; font-size: 14px; }
    .preview > small { color: #5d6b8a; font-size: 13px; line-height: 1.5; }
    .compare { display: grid; grid-template-columns: 1fr auto 1fr; align-items: center; gap: 12px; }
    .col { display: flex; flex-direction: column; gap: 3px; padding: 12px 14px; border: 1px solid #e3e8f3; border-radius: 10px; background: #fff; }
    .col--new { border-color: #2158d8; background: #f4f7fd; }
    .col__label { color: #5d6b8a; font-size: 12px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; }
    .col strong { font-size: 20px; font-weight: 800; overflow-wrap: anywhere; }
    .col small { color: #5d6b8a; font-size: 13px; }
    .arrow { color: #5d6b8a; font-size: 20px; }
    .how { margin-top: 10px; }
    .how summary { cursor: pointer; padding: 8px 12px; border-radius: 10px; background: #fff; border: 1px solid #e3e8f3; font-size: 14px; font-weight: 600; }
    .how summary:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 2px; }
    .steps { margin: 10px 0 0; padding-left: 20px; font-size: 14px; line-height: 1.6; }

    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    @media (max-width: 560px) {
      .overlay { padding: 12px; } .dialog { padding: 20px; }
      .compare { grid-template-columns: 1fr; } .arrow { justify-self: center; transform: rotate(90deg); }
      .actions { flex-direction: column-reverse; } .btn { width: 100%; }
    }
  `,
})
export class ChangeCurrencyDialogComponent implements OnInit {
  private readonly api = inject(TransactionService);
  private readonly currencyService = inject(CurrencyService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly payment = input.required<TransactionItem>();

  readonly changed = output<ChangeCurrencyResult>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly currencies = signal<Currency[]>([]);
  readonly currenciesError = signal(false);
  readonly preview = signal<CurrencyChangePreview | null>(null);
  readonly previewBusy = signal(false);
  readonly previewError = signal<string | null>(null);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  readonly currencyCtl = new FormControl<number | null>(null);
  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] });

  private readonly select$ = new Subject<number | null>();

  readonly purposeLabel = computed(() => PURPOSE_LABELS[this.payment().purpose]);

  readonly canSubmit = computed(() => {
    const p = this.preview();
    return (
      !this.submitting() &&
      !this.previewBusy() &&
      this.previewError() === null &&
      !!p && p.canChange && p.isChange && !!p.proposed
    );
  });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });

    this.select$
      .pipe(
        tap((id) => {
          this.preview.set(null);
          this.previewError.set(null);
          this.previewBusy.set(id !== null);
        }),
        switchMap((id) =>
          id === null
            ? of(null)
            : this.api.currencyPreview(this.payment().id, id).pipe(
                catchError((err: HttpErrorResponse) => {
                  this.previewError.set(this.previewMessage(err));
                  if (err.status === 404) this.stale.emit();
                  return of(null);
                }),
              ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((p) => {
        this.preview.set(p);
        this.previewBusy.set(false);
      });

    this.currencyCtl.valueChanges.pipe(takeUntilDestroyed()).subscribe((id) => {
      this.error.set(null);
      this.select$.next(id);
    });

    afterNextRender(() =>
      (this.host.nativeElement.querySelector('#cc-currency') as HTMLElement | null)?.focus(),
    );
  }

  ngOnInit(): void {
    this.loadCurrencies();
  }

  loadCurrencies(): void {
    this.currenciesError.set(false);
    this.currencyService.getAll().subscribe({
      next: (list) => {
        this.currencies.set(list);

        const id = pickInitialCurrency(list, this.payment().paidCurrencyId);
        if (id !== null) this.currencyCtl.setValue(id);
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
    if (!this.note.dirty) this.close();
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

  submit(): void {
    const proposed = this.preview()?.proposed;
    const selected = this.currencyCtl.value;

    if (this.submitting() || !this.canSubmit() || !proposed || selected === null) return;
    if (this.note.invalid) {
      this.note.markAsTouched();
      return;
    }

    this.error.set(null);
    this.submitting.set(true);

    this.api
      .changeCurrency(this.payment().id, {
        paidCurrencyId: selected,
        expectedPaidAmount: proposed.paidAmount,
        note: this.note.value.trim() || null,
      })
      .subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.changed.emit(res);
        },
        error: (err: HttpErrorResponse) => {
          this.submitting.set(false);
          this.error.set(this.messageFor(err));

          if (err.status === 400 || err.status === 409) this.select$.next(selected);
          if (err.status === 400 || err.status === 404 || err.status === 409) this.stale.emit();
        },
      });
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';

    const fieldMessage = Object.values(extractFieldErrors(err)).flat()[0];
    const fromServer = fieldMessage ?? err.error?.detail ?? err.error?.message ?? err.error?.title;

    if (err.status === 404) return 'Uplata više ne postoji ili je ne možete mijenjati.';
    if (err.status === 409) return fromServer ?? 'Podaci su u međuvremenu izmijenjeni. Pregledajte novi iznos i potvrdite ponovo.';
    return fromServer ?? 'Promjena valute nije uspjela. Pokušajte ponovo.';
  }

  private previewMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Preračun trenutno nije moguć.';
    if (err.status === 404) return 'Uplata više ne postoji ili je ne možete mijenjati.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Preračun trenutno nije moguć.';
  }

  currentRateText(c: CurrentConversion): string {
    return rateLine(this.payment().originalCurrencyCode, c.paidCurrencyCode, c.appliedRate);
  }

  proposedRateText(rate: number, paidCurrencyCode: string): string {
    return rateLine(this.payment().originalCurrencyCode, paidCurrencyCode, rate);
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