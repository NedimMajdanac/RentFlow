import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, inject, signal } from '@angular/core';
import { SignOutService } from '../../../core/services/sign-out.service';
import { SettingsService } from '../services/settings.service';

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';

/** Sign out on every device. The action is confirmed in a modal. Declared in SettingsModule. */
@Component({
  selector: 'app-sessions-card',
  standalone: false,
  template: `
    <section class="card" aria-labelledby="ses-title">
      <h3 id="ses-title">Sesije</h3>
      <p class="lead">
        Ako ste se prijavili na tuđem uređaju ili sumnjate da neko koristi vaš račun, odjavite se sa svih uređaja.
      </p>
      <div class="actions"><button type="button" class="btn btn--danger-light" (click)="open()">Odjavi me sa svih uređaja</button></div>
    </section>

    @if (asking()) {
      <div class="overlay" (click)="close()">
        <div class="dialog" role="alertdialog" aria-modal="true" aria-labelledby="ses-dlg-title" aria-describedby="ses-dlg-text"
             (click)="$event.stopPropagation()" (keydown)="trapTab($event)">
          <h2 id="ses-dlg-title">Odjaviti se sa svih uređaja?</h2>
          <p id="ses-dlg-text" class="text">
            Sve vaše sesije prestaju važiti, uključujući ovu. Za nastavak rada morate se ponovo prijaviti. Ovo se ne može poništiti.
          </p>

          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          <div class="actions">
            <button type="button" id="ses-cancel" class="btn btn--light" (click)="close()" [disabled]="busy()">Odustani</button>
            <button type="button" class="btn btn--danger" (click)="confirm()" [disabled]="busy()">{{ busy() ? 'Obrada...' : 'Odjavi me' }}</button>
          </div>
        </div>
      </div>
    }
  `,
  styleUrls: ['../shared/settings-cards.css'],
  styles: `
    .overlay { position: fixed; inset: 0; z-index: 310; display: grid; place-items: center; padding: 24px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 460px; padding: 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .dialog h2 { margin: 0; font-size: 22px; font-weight: 800; }
    .text { margin-top: 12px; color: #5d6b8a; font-size: 14px; line-height: 1.55; }
    .dialog .alert { margin: 14px 0 0; }
    .dialog .actions { margin-top: 22px; }
    @media (max-width: 560px) { .overlay { padding: 12px; } .dialog { padding: 20px; } }
  `,
})
export class SessionsCardComponent {
  private readonly api = inject(SettingsService);
  private readonly signOut = inject(SignOutService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly asking = signal(false);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  private opener: HTMLElement | null = null;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
    });
  }

  open(): void {
    this.opener = this.document.activeElement as HTMLElement | null;
    this.error.set(null);
    this.asking.set(true);
    this.document.body.style.overflow = 'hidden';

    setTimeout(() => (this.host.nativeElement.querySelector('#ses-cancel') as HTMLElement | null)?.focus());
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    this.close();
  }

  close(): void {
    if (this.busy() || !this.asking()) return;
    this.asking.set(false);
    this.document.body.style.overflow = '';
    this.opener?.focus?.(); // give the focus back to the button that opened the dialog
  }

  confirm(): void {
    if (this.busy()) return;

    this.busy.set(true);
    this.error.set(null);

    this.api.signOutEverywhere().subscribe({
      next: () => {
        this.busy.set(false);
        this.signOut.signOut();
      },
      error: (err: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(
          err.status === 0
            ? 'Server nije dostupan. Pokušajte ponovo.'
            : (err.error?.detail ?? err.error?.message ?? 'Odjava nije uspjela. Pokušajte ponovo.'),
        );
      },
    });
  }

  trapTab(event: KeyboardEvent): void {
    if (event.key !== 'Tab') return;
    const items = Array.from(this.host.nativeElement.querySelectorAll(`.dialog ${FOCUSABLE.split(', ').join(', .dialog ')}`)) as HTMLElement[];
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