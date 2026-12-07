import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { normalizeBlobError } from '../../../core/http/blob-errors';
import { FileDownloadService } from '../../../core/services/file-download.service';
import { fileNameFromDisposition } from '../../../core/utils/download';
import { IconComponent } from '../../../shared/ui/icon.component';
import { ContractStatus } from '../contract.models';
import { ContractPdfService, DocumentKind } from '../services/contract-pdf.service';

@Component({
  selector: 'app-contract-document-card',
  standalone: true,
  imports: [IconComponent],
  template: `
    <section class="card" aria-labelledby="doc-title">
      <h2 id="doc-title">Dokument</h2>

      <div class="doc">
        <span class="doc__icon" aria-hidden="true"><app-icon name="file" [size]="26" /></span>
        <div class="doc__text">
          <strong>{{ title() }}</strong>
          <span class="doc__no">Broj: {{ documentNumber() }}</span>
        </div>
      </div>

      <p class="note" id="doc-note">{{ note() }}</p>

      @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }
      @if (done(); as m) { <p class="ok" role="status">{{ m }}</p> }

      <button type="button" class="btn" [disabled]="busy()" [attr.aria-busy]="busy()"
              aria-describedby="doc-note" (click)="download()">
        @if (busy()) {
          <span class="spinner" aria-hidden="true"></span> Generisanje dokumenta...
        } @else {
          <app-icon name="download" [size]="18" /> Preuzmi PDF
        }
      </button>

      <small class="privacy">Dokument sadrži lične podatke obje strane. Čuvajte ga i dijelite pažljivo.</small>
    </section>
  `,
  styles: `
    :host { display: block; color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, p { margin: 0; }
    .card { display: flex; flex-direction: column; align-items: flex-start; gap: 12px; padding: 22px 24px 24px; border: 1px solid #e3e8f3; border-radius: 14px; background: #fff; }
    .card h2 { font-size: 18px; font-weight: 800; }
    .doc { display: flex; align-items: center; gap: 14px; width: 100%; padding: 12px 14px; border-radius: 12px; background: #f4f7fd; }
    .doc__icon { display: grid; place-items: center; flex: none; width: 46px; height: 46px; border-radius: 12px; background: #e9f0fd; color: #2158d8; }
    .doc__text { display: flex; flex-direction: column; gap: 2px; min-width: 0; }
    .doc__text strong { font-size: 15px; overflow-wrap: anywhere; }
    .doc__no { color: #5d6b8a; font-size: 13px; overflow-wrap: anywhere; }
    .note { color: #14213d; font-size: 14px; line-height: 1.55; }
    .alert { width: 100%; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .ok { width: 100%; padding: 10px 12px; border-radius: 10px; background: #e3f6ec; color: #12805c; font-size: 13px; line-height: 1.5; overflow-wrap: anywhere; }
    .btn { display: inline-flex; align-items: center; justify-content: center; gap: 10px; width: 100%; height: 46px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .7; cursor: progress; }
    .privacy { color: #5d6b8a; font-size: 12px; line-height: 1.5; }
    .spinner { width: 18px; height: 18px; border: 3px solid rgba(255, 255, 255, .4); border-top-color: #fff; border-radius: 50%; animation: spin .8s linear infinite; }
    @keyframes spin { to { transform: rotate(360deg); } }
    @media (prefers-reduced-motion: reduce) { .spinner { animation-duration: 2.4s; } }
  `,
})
export class ContractDocumentCardComponent {
  private readonly pdf = inject(ContractPdfService);
  private readonly files = inject(FileDownloadService);

  readonly kind = input.required<DocumentKind>();
  readonly contractId = input.required<number>();
  readonly documentNumber = input.required<string>();
  readonly status = input.required<ContractStatus>();

  readonly unavailable = output<void>();

  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly done = signal<string | null>(null);
  private doneTimer?: ReturnType<typeof setTimeout>;

  readonly title = computed(() => (this.kind() === 'sale' ? 'Ugovor o kupoprodaji nekretnine' : 'Ugovor o najmu nekretnine'));

  readonly note = computed(() => {
    switch (this.status()) {
      case 'Draft':
        return 'Ugovor je u pripremi. Možete preuzeti nacrt za pregled: na dokumentu je oznaka „NACRT“ i ne važi dok ga ne potpišu obje strane.';
      case 'Terminated':
        return 'Ugovor je raskinut. Dokument se i dalje može preuzeti, ali nosi oznaku „RASKINUT“.';
      default:
        return 'Dokument se generiše iz podataka sačuvanih u aplikaciji: nekretnina, strane ugovora i dogovoreni uslovi.';
    }
  });

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.doneTimer));
  }

  async download(): Promise<void> {
    if (this.busy()) return;

    clearTimeout(this.doneTimer);
    this.error.set(null);
    this.done.set(null);
    this.busy.set(true);

    try {
      const res = await firstValueFrom(this.pdf.fetch(this.kind(), this.contractId()));
      const blob = res.body;

      if (!blob || blob.size === 0 || !blob.type.toLowerCase().includes('pdf')) {
        this.error.set('Server nije vratio ispravan PDF dokument. Pokušajte ponovo.');
        return;
      }

      const name = fileNameFromDisposition(res.headers.get('Content-Disposition')) ?? this.fallbackName();
      this.files.save(blob, name);

      this.done.set(`Preuzimanje je pokrenuto: ${name}`);
      this.doneTimer = setTimeout(() => this.done.set(null), 8000);
    } catch (e) {
      const err = e instanceof HttpErrorResponse ? await normalizeBlobError(e) : null;
      this.error.set(this.messageFor(err));

      if (err?.status === 404) this.unavailable.emit();
    } finally {
      this.busy.set(false);
    }
  }

  private fallbackName(): string {
    const prefix = this.kind() === 'sale' ? 'ugovor-o-kupoprodaji' : 'ugovor-o-najmu';
    return `${prefix}-${this.documentNumber()}.pdf`;
  }

  private messageFor(err: HttpErrorResponse | null): string {
    if (!err) return 'Generisanje dokumenta nije uspjelo. Pokušajte ponovo.';
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    if (err.status === 401) return 'Sesija je istekla. Prijavite se ponovo.';
    if (err.status === 404) return 'Ugovor više ne postoji ili nemate pravo da ga preuzmete.';

    const fromServer = Object.values(extractFieldErrors(err)).flat()[0] ?? err.error?.detail ?? err.error?.message;
    return fromServer ?? 'Generisanje dokumenta nije uspjelo. Pokušajte ponovo.';
  }
}