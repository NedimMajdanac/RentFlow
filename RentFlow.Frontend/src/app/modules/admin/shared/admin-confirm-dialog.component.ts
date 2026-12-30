import { DOCUMENT } from '@angular/common';
import { Component, DestroyRef, ElementRef, HostListener, afterNextRender, inject, input, output } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

@Component({
  selector: 'app-admin-confirm-dialog',
  standalone: false,
  template: `
    <div class="overlay" (click)="close()">
      <div class="dialog" role="alertdialog" aria-modal="true" aria-labelledby="ac-title" aria-describedby="ac-text"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <h2 id="ac-title">{{ title() }}</h2>
        <p class="subject">{{ subject() }}</p>
        <p id="ac-text" class="text">{{ text() }}</p>

        @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

        @if (withNote()) {
          <div class="field">
            <label for="ac-note">Napomena <span class="opt">opcionalno</span></label>
            <textarea id="ac-note" rows="3" [formControl]="note" placeholder="Npr. oglas krši pravila korištenja"
                      [class.is-invalid]="note.invalid"></textarea>
            <div class="counter">{{ note.value.length }} / 1000</div>
            @if (note.invalid) { <small class="error" role="alert">Najviše 1000 znakova.</small> }
          </div>
        }

        <div class="actions">
          <button type="button" id="ac-cancel" class="btn btn--light" (click)="close()" [disabled]="busy()">Odustani</button>
          <button type="button" class="btn" [class.btn--danger]="danger()" (click)="confirm()" [disabled]="busy()">
            {{ busy() ? 'Obrada...' : confirmLabel() }}
          </button>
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
    .subject { margin-top: 14px; padding: 12px 16px; border-radius: 10px; background: #f4f7fd; font-size: 14px; font-weight: 700; overflow-wrap: anywhere; }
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
export class AdminConfirmDialogComponent {
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly title = input.required<string>();
  readonly subject = input.required<string>();
  readonly text = input.required<string>();
  readonly confirmLabel = input.required<string>();
  readonly danger = input(false);
  readonly withNote = input(false);

  readonly busy = input(false);
  readonly error = input<string | null>(null);

  readonly confirmed = output<string | null>();
  readonly closed = output<void>();

  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] });

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });

    afterNextRender(() => (this.host.nativeElement.querySelector('#ac-note, #ac-cancel') as HTMLElement | null)?.focus());
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  close(): void {
    if (!this.busy()) this.closed.emit();
  }

  confirm(): void {
    if (this.busy()) return;
    if (this.note.invalid) {
      this.note.markAsTouched();
      return;
    }
    this.confirmed.emit(this.withNote() ? this.note.value.trim() || null : null);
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
}