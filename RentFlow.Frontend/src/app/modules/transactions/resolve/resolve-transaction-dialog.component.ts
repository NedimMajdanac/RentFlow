import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, afterNextRender, inject, input, output, signal, computed } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { TransactionService } from '../services/transaction.service';
import { PURPOSE_LABELS } from '../shared/transaction-labels';
import { ResolveResult, TransactionItem } from '../transaction.models';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

@Component({
  selector: 'app-resolve-transaction-dialog',
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `
    <div class="overlay" (click)="close()">
      <div class="dialog" role="alertdialog" aria-modal="true" aria-labelledby="rs-title" aria-describedby="rs-text"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <h2 id="rs-title">{{ action() === 'confirm' ? 'Potvrditi uplatu?' : 'Odbiti uplatu?' }}</h2>

        <p class="summary">
          <strong>{{ purpose() }}: {{ money() }}</strong>
          @if (converted()) {
             <span>Plaća se u {{ item().paidCurrencyCode }}: <b>{{ paid() }}</b> · 1 {{ item().originalCurrencyCode }} = {{ rate() }} {{ item().paidCurrencyCode }}</span>
          }
          <span>{{ item().propertyTitle }} · {{ item().documentNumber }}</span>
          <span>Platilac: {{ item().payerName }} · datum uplate {{ date() }}</span>
        </p>

        <p id="rs-text" class="text">
          {{ action() === 'confirm'
            ? 'Potvrdom se bilježi da je novac primljen, u iznosu i valuti prikazanim iznad. Ako ih je druga strana u međuvremenu promijenila, potvrda se odbija i možete ih ponovo pregledati. Uplata se poslije potvrde ne mijenja: ispravke idu preko povrata.'
            : 'Odbijena uplata ostaje u historiji, ali se ne računa kao plaćena. Platilac vidi vašu napomenu.' }}
        </p>

        @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

        <div class="field">
          <label for="rs-note">Napomena <span class="opt">opcionalno</span></label>
          <textarea id="rs-note" rows="3" [formControl]="note"
                    [placeholder]="action() === 'confirm' ? 'Npr. primljeno na račun' : 'Npr. uplata nije stigla na račun'"
                    [class.is-invalid]="note.invalid"></textarea>
          <div class="counter">{{ note.value.length }} / 500</div>
          @if (note.invalid) { <small class="error" role="alert">Najviše 500 znakova.</small> }
        </div>

        <div class="actions">
          <button type="button" class="btn btn--light" (click)="close()" [disabled]="submitting()">{{ outdated() ? 'Zatvori' : 'Odustani' }}</button>
          @if (!outdated()) {
            <button type="button" class="btn" [class.btn--danger]="action() === 'fail'" (click)="submit()" [disabled]="submitting()">
              {{ submitting() ? 'Obrada...' : action() === 'confirm' ? 'Potvrdi uplatu' : 'Odbij uplatu' }}
            </button>
          }
        </div>
      </div>
    </div>
  `,
  styles: `
    :host { color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, p { margin: 0; }
    .overlay { position: fixed; inset: 0; z-index: 310; display: grid; place-items: center; padding: 24px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 480px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    h2 { font-size: 22px; font-weight: 800; }
    .summary { display: flex; flex-direction: column; gap: 2px; margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; }
    .summary strong { overflow-wrap: anywhere; }
    .summary span { color: #5d6b8a; overflow-wrap: anywhere; }
    .text { margin-top: 14px; color: #5d6b8a; font-size: 14px; line-height: 1.55; }
    .alert { margin-top: 14px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .field { margin-top: 16px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    .opt { margin-left: 8px; padding: 2px 9px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 600; }
    textarea { width: 100%; padding: 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; line-height: 1.5; outline: none; resize: vertical; transition: border-color .15s, box-shadow .15s; }
    textarea:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .counter { margin-top: 4px; text-align: right; color: #5d6b8a; font-size: 12px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }
    .actions { display: flex; justify-content: flex-end; gap: 12px; margin-top: 20px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .6; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    .btn--danger { background: #d93025; }
    .btn--danger:hover:not(:disabled) { background: #b3261b; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } .actions { flex-direction: column-reverse; } .btn { width: 100%; } }
  `,
})
export class ResolveTransactionDialogComponent {
  private readonly api = inject(TransactionService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly item = input.required<TransactionItem>();
  readonly action = input.required<'confirm' | 'fail'>();

  readonly done = output<ResolveResult>();
  readonly stale = output<void>();
  readonly closed = output<void>();

  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(500)] });

  readonly outdated = signal(false);

  readonly converted = computed(() => this.item().paidCurrencyCode !== this.item().originalCurrencyCode);

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });
    afterNextRender(() => (this.host.nativeElement.querySelector('#rs-note') as HTMLElement | null)?.focus());
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  paid(): string {
  return formatMoney(this.item().paidAmount, this.item().paidCurrencyCode);
  }

  rate(): string {
    return formatRate(this.item().appliedRate);
  }

  close(): void {
    if (!this.submitting()) this.closed.emit();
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

  purpose(): string {
    return PURPOSE_LABELS[this.item().purpose];
  }

  money(): string {
    return formatMoney(this.item().originalAmount, this.item().originalCurrencyCode);
  }

  date(): string {
    return formatDateOnly(this.item().paymentDate);
  }

  submit(): void {
    if (this.submitting()) return;
    this.error.set(null);

    if (this.note.invalid) {
      this.note.markAsTouched();
      return;
    }

    const note = this.note.value.trim() || null;
    const item = this.item();
    
    const call$ =
      this.action() === 'confirm'
      ? this.api.confirm(item.id, note, { paidAmount: item.paidAmount, paidCurrencyId: item.paidCurrencyId })
      : this.api.fail(item.id, note);
    
    this.submitting.set(true);
    call$.subscribe({
      next: (res) => {
        this.submitting.set(false);
        this.done.emit(res);
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.error.set(this.messageFor(err));
        if (err.status === 409) this.outdated.set(true);

        if (err.status === 400 || err.status === 404 || err.status === 409) this.stale.emit();
      },
    });
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';

    const fieldMessage = Object.values(extractFieldErrors(err)).flat()[0];
    const fromServer = fieldMessage ?? err.error?.detail ?? err.error?.message ?? err.error?.title;

    if (err.status === 404) return 'Uplata više ne postoji ili je ne možete obraditi.';
    if (err.status === 409) return fromServer ?? 'Ugovor je u međuvremenu izmijenjen. Osvježeno je novo stanje.';
    return fromServer ?? 'Radnja nije uspjela. Pokušajte ponovo.';
  }
}