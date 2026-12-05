import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, ElementRef, HostListener, OnInit, afterNextRender, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { extractFieldErrors } from '../../../core/http/api-error';
import { daysBetween, formatDateOnly, formatTimestamp, parseUtc } from '../../../core/utils/date-utils';
import { mediaUrl } from '../../../core/utils/media-url';
import { IconComponent } from '../../../shared/ui/icon.component';
import { PROPERTY_TYPE_OPTIONS } from '../../properties/property.models';
import {
  RECEIVED_STATUS_HINTS,
  REQUEST_STATUS_LABELS,
  RequestDetails,
  RequestParty,
  RequestStatus,
} from '../request.models';
import { RequestService } from '../services/request.service';
import { Router } from '@angular/router';
import { ContractTermsDialogComponent } from '../../contracts/terms/contract-terms-dialog.component';
import { TermsInitial } from '../../contracts/contract.models';
import { SalePriceDialogComponent } from '../../sales/price/sale-price-dialog.component';
import { SaleInitial } from '../../sales/sale.models';



const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled])';
const CURRENCY_LABELS: Record<string, string> = { BAM: 'KM', EUR: 'EUR' };

type Intent = 'accept' | 'reject';

@Component({
  selector: 'app-request-decision-dialog',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, IconComponent, ContractTermsDialogComponent, SalePriceDialogComponent],
  template: `
    <div class="overlay" (click)="close()">
      <div class="dialog" role="dialog" aria-modal="true" aria-labelledby="dec-title"
           (click)="$event.stopPropagation()" (keydown)="trapTab($event)">

        <header class="head">
          <h2 id="dec-title">{{ title() }}</h2>
          <button type="button" id="dec-close" class="x" aria-label="Zatvori" (click)="close()">
            <app-icon name="close" [size]="20" />
          </button>
        </header>

        @if (loading()) {
          <p class="state">Učitavanje zahtjeva...</p>
        } @else if (loadError() === 'notFound') {
          <div class="state">
            <p>Zahtjev ne postoji ili nemate pravo da ga vidite.</p>
            <button type="button" class="btn btn--light" (click)="close()">Zatvori</button>
          </div>
        } @else if (loadError() === 'failed') {
          <div class="state state--error">
            <p>Zahtjev se nije mogao učitati.</p>
            <button type="button" class="btn" (click)="reload()">Pokušaj ponovo</button>
          </div>
        } @else if (details(); as d) {

         @if (d.canCreateContract) {
          <section class="decide">
            <p class="muted note">Zahtjev je prihvaćen, a oglas je rezervisan. Napravite ugovor o najmu s najmoprimcem.</p>
            <div class="actions">
              <button type="button" class="btn" (click)="contractOpen.set(true)">Napravi ugovor o najmu</button>
            </div>
          </section>
        } @else if (d.canCreateSale) {
          <section class="decide">
            <p class="muted note">Zahtjev za kupovinu je prihvaćen, a oglas je rezervisan. Evidentirajte dogovor o prodaji s kupcem.</p>
            <div class="actions">
              <button type="button" class="btn" (click)="saleOpen.set(true)">Evidentiraj prodaju</button>
            </div>
          </section>
        } @else if (d.contractId) {
          <section class="decide">
            <div class="actions">
              <a class="btn btn--light" [routerLink]="agreementLink(d)">
                {{ d.listing.listingType === 'Sale' ? 'Pogledaj prodaju' : 'Pogledaj ugovor' }}
              </a>
            </div>
          </section>
        }

          @if (banner(); as b) { <div class="banner" role="status">{{ b }}</div> }
          @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }

          <!-- status -->
          <div class="statusrow">
            <span [class]="'chip chip--' + d.status">{{ statusLabel(d.status) }}</span>
            <span class="muted">{{ statusHint(d.status) }}</span>
            <span class="muted sent">Poslano: {{ sentOn(d) }}</span>
          </div>

          <!-- listing -->
          <section class="box">
            <h3>Oglas</h3>
            <div class="listing">
              <div>
                @if (isPublic(d)) {
                  <a class="listing__title" [routerLink]="['/listings', d.listing.id]">{{ d.listing.title }}</a>
                } @else {
                  <span class="listing__title">{{ d.listing.title }}</span>
                }
                <small>{{ d.listing.cityName }}, BiH · {{ typeLabel(d) }}</small>
              </div>
              <strong class="price">{{ price(d) }}@if (d.listing.listingType === 'Rent') {<small> / mj.</small>}</strong>
            </div>
          </section>

          <!-- requester -->
          <section class="box">
            <h3>Podnosilac zahtjeva</h3>
            <div class="person">
              <span class="avatar">
                {{ initials(d.requester.name) }}
                @if (avatar(d.requester); as src) { <img [attr.src]="src" alt="" (error)="hideBroken($event)" /> }
              </span>
              <div class="person__text">
                <strong>
                  {{ d.requester.name }}
                  @if (d.requester.isVerified) {
                    <span class="verified" title="Verifikovan profil"><app-icon name="check" [size]="12" /></span>
                  }
                </strong>
                <small>{{ memberSince(d.requester) }}</small>
              </div>
            </div>

            @if (d.requester.contact; as c) {
              <ul class="contact" aria-label="Kontakt podnosioca">
                @if (c.phone) { <li><span>Telefon</span><a [href]="'tel:' + c.phone">{{ c.phone }}</a></li> }
                <li><span>Email</span><a [href]="'mailto:' + c.email">{{ c.email }}</a></li>
              </ul>
            } @else if (d.status === 'Pending') {
              <p class="muted note">Kontakt podnosioca bit će vidljiv nakon prihvatanja zahtjeva.</p>
            }
          </section>

          <!-- request content -->
          <section class="box">
            <h3>Zahtjev</h3>
            <dl class="meta">
              @if (period(d); as p) { <div><dt>Željeni period</dt><dd>{{ p }}</dd></div> }
              <div><dt>Vrsta</dt><dd>{{ d.listing.listingType === 'Rent' ? 'Najam' : 'Kupovina' }}</dd></div>
            </dl>
            @if (d.message) {
              <p class="msg">{{ d.message }}</p>
            } @else {
              <p class="muted">Podnosilac nije ostavio poruku.</p>
            }
          </section>

          <!-- recorded decision -->
          @if (d.respondedAtUtc) {
            <section class="box">
              <h3>Odgovor</h3>
              <dl class="meta">
                <div><dt>Datum odgovora</dt><dd>{{ answeredOn(d) }}</dd></div>
              </dl>
              @if (d.responseNote) { <p class="msg">{{ d.responseNote }}</p> }
            </section>
          }

          <!-- decision -->
          @if (d.canRespond) {
            <section class="decide">
              @if (d.acceptBlockedReason; as why) {
                <div class="alert alert--warn" role="alert">Zahtjev trenutno nije moguće prihvatiti: {{ why }}</div>
              }

              <div class="field">
                <label for="dec-note">Napomena podnosiocu <span class="opt">opcionalno</span></label>
                <textarea id="dec-note" rows="3" [formControl]="note"
                          placeholder="Npr. dogovor o razgledanju ili razlog odbijanja"
                          [class.is-invalid]="note.invalid && note.touched"></textarea>
                <div class="counter">{{ note.value.length }} / 1000</div>
                @if (note.invalid && note.touched) { <small class="error" role="alert">Najviše 1000 znakova.</small> }
              </div>

              @if (!intent()) {
                <div class="actions">
                  <button type="button" class="btn btn--danger-light" (click)="ask('reject')">Odbij zahtjev</button>
                  <button type="button" class="btn" [disabled]="!d.canAccept" (click)="ask('accept')">Prihvati zahtjev</button>
                </div>
              } @else {
                <div class="confirm" role="group" aria-labelledby="dec-confirm">
                  <p id="dec-confirm">
                    @if (intent() === 'accept') {
                      Prihvatanjem zahtjeva oglas postaje <strong>rezervisan</strong>, a svi ostali zahtjevi na čekanju za ovaj oglas bit će odbijeni.
                    } @else {
                      Odbijanje se ne može poništiti. Podnosilac će vidjeti da je zahtjev odbijen.
                    }
                  </p>
                  <div class="actions">
                    <button type="button" class="btn btn--light" [disabled]="submitting()" (click)="intent.set(null)">Nazad</button>
                    <button type="button" id="dec-confirm-btn" class="btn" [class.btn--danger]="intent() === 'reject'"
                            [disabled]="submitting()" (click)="confirm()">
                      {{ submitting() ? 'Obrada...' : intent() === 'accept' ? 'Potvrdi prihvatanje' : 'Potvrdi odbijanje' }}
                    </button>
                  </div>
                </div>
              }
            </section>
          }
        }
      </div>
    </div>
    @if (contractOpen()) {
   @if (details(); as d) {
    <app-contract-terms-dialog mode="create"
                               [requestId]="d.id"
                               [title]="d.listing.title"
                               [otherPartyLabel]="'Najmoprimac: ' + d.requester.name"
                               [initial]="contractInitial()"
                               (saved)="onContractCreated($event)"
                               (stale)="decided.emit(); reload()"
                               (closed)="closeContractDialog()" />
  }
}
  @if (saleOpen()) {
  @if (details(); as d) {
    <app-sale-price-dialog mode="create"
                           [requestId]="d.id"
                           [title]="d.listing.title"
                           [otherPartyLabel]="'Kupac: ' + d.requester.name"
                           [initial]="saleInitial()"
                           [listingPriceText]="price(d)"
                           (saved)="onSaleCreated($event)"
                           (stale)="decided.emit(); reload()"
                           (closed)="closeSaleDialog()" />
  }
}
  `,
  styles: `
    :host { color: #14213d; font-family: Inter, 'Segoe UI', system-ui, sans-serif; }
    * { box-sizing: border-box; }
    h2, h3, p, dl, dd { margin: 0; }
    .overlay { position: fixed; inset: 0; z-index: 300; display: grid; place-items: start center; padding: 32px 16px; background: rgba(15, 29, 59, .55); overflow-y: auto; }
    .dialog { width: 100%; max-width: 640px; padding: 24px 28px 28px; border-radius: 16px; background: #fff; box-shadow: 0 20px 60px rgba(0, 0, 0, .3); }
    .head { display: flex; align-items: center; justify-content: space-between; gap: 12px; margin-bottom: 16px; }
    .head h2 { font-size: 22px; font-weight: 800; letter-spacing: -0.01em; }
    .x { display: grid; place-items: center; width: 38px; height: 38px; border: 0; border-radius: 50%; background: #f1f4fa; color: #14213d; cursor: pointer; }
    .x:hover { background: #e3e8f3; }
    .state { padding: 40px 0; text-align: center; color: #5d6b8a; display: flex; flex-direction: column; align-items: center; gap: 12px; }
    .state--error p { color: #d93025; }

    .statusrow { display: flex; align-items: center; flex-wrap: wrap; gap: 8px 14px; margin-bottom: 16px; }
    .sent { margin-left: auto; }
    .muted { color: #5d6b8a; font-size: 13px; }
    .chip { display: inline-block; padding: 7px 14px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 700; white-space: nowrap; }
    .chip--Pending { background: #fff3d6; color: #8a5a00; }
    .chip--Accepted { background: #e3f6ec; color: #12805c; }
    .chip--Rejected { background: #fdecea; color: #a1261b; }
    .chip--Cancelled { background: #e4e8f1; color: #44506b; }

    .box { margin-bottom: 14px; padding: 16px 18px; border: 1px solid #e3e8f3; border-radius: 12px; }
    .box h3 { margin-bottom: 10px; color: #5d6b8a; font-size: 12px; font-weight: 700; letter-spacing: .05em; text-transform: uppercase; }
    .listing { display: flex; align-items: flex-start; justify-content: space-between; gap: 16px; }
    .listing > div { display: flex; flex-direction: column; gap: 4px; min-width: 0; }
    .listing__title { color: #14213d; font-size: 16px; font-weight: 700; text-decoration: none; overflow-wrap: anywhere; }
    a.listing__title:hover { color: #2158d8; text-decoration: underline; }
    .listing small { color: #5d6b8a; font-size: 13px; }
    .price { flex: none; font-size: 16px; font-weight: 800; white-space: nowrap; }
    .price small { color: #5d6b8a; font-size: 12px; font-weight: 500; }

    .person { display: flex; align-items: center; gap: 14px; }
    .avatar { position: relative; display: grid; place-items: center; flex: none; width: 52px; height: 52px; overflow: hidden; border-radius: 50%; background: #2158d8; color: #fff; font-size: 17px; font-weight: 700; }
    .avatar img { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; }
    .person__text { display: flex; flex-direction: column; gap: 2px; }
    .person__text strong { display: flex; align-items: center; gap: 8px; font-size: 16px; }
    .person__text small { color: #5d6b8a; font-size: 13px; }
    .verified { display: inline-grid; place-items: center; width: 18px; height: 18px; border-radius: 5px; background: #2158d8; color: #fff; }
    .contact { display: grid; gap: 6px; margin: 14px 0 0; padding: 12px 14px; list-style: none; border-radius: 10px; background: #e3f6ec; }
    .contact li { display: flex; justify-content: space-between; gap: 12px; font-size: 14px; }
    .contact span { color: #12805c; }
    .contact a { color: #14213d; font-weight: 600; text-decoration: none; overflow-wrap: anywhere; }
    .contact a:hover { text-decoration: underline; }
    .note { margin-top: 12px; }

    .meta { display: grid; gap: 6px; }
    .meta div { display: flex; flex-wrap: wrap; gap: 4px 14px; font-size: 14px; }
    .meta dt { min-width: 120px; color: #5d6b8a; }
    .meta dd { font-weight: 600; }
    .msg { margin-top: 10px; padding: 12px 14px; border-radius: 10px; background: #f6f8fd; font-size: 14px; line-height: 1.55; white-space: pre-line; overflow-wrap: anywhere; }

    .banner { margin-bottom: 14px; padding: 12px 14px; border-radius: 10px; background: #e3f6ec; color: #12805c; font-size: 14px; font-weight: 600; }
    .alert { margin-bottom: 14px; padding: 12px 14px; border-radius: 10px; background: #fdecea; color: #a1261b; font-size: 14px; }
    .alert--warn { background: #fff7e6; color: #8a5a00; }

    .decide { margin-top: 18px; padding-top: 18px; border-top: 1px solid #e3e8f3; }
    .field { margin-bottom: 14px; }
    .field label { display: block; margin-bottom: 6px; font-size: 14px; font-weight: 700; }
    .opt { margin-left: 8px; padding: 2px 9px; border-radius: 999px; background: #eef2f8; color: #5d6b8a; font-size: 12px; font-weight: 600; }
    textarea { width: 100%; padding: 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; line-height: 1.5; outline: none; resize: vertical; transition: border-color .15s, box-shadow .15s; }
    textarea:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }
    .is-invalid { border-color: #d93025 !important; }
    .counter { margin-top: 4px; text-align: right; color: #5d6b8a; font-size: 12px; }
    .error { display: block; margin-top: 6px; color: #d93025; font-size: 13px; }

    .confirm { padding: 14px 16px; border-radius: 10px; background: #f4f7fd; }
    .confirm p { font-size: 14px; line-height: 1.55; }
    .actions { display: flex; justify-content: flex-end; flex-wrap: wrap; gap: 12px; margin-top: 14px; }
    .btn { display: inline-flex; align-items: center; justify-content: center; height: 44px; padding: 0 22px; border: 0; border-radius: 10px; background: #2158d8; color: #fff; font: inherit; font-size: 15px; font-weight: 600; cursor: pointer; transition: background .15s; }
    .btn:hover:not(:disabled) { background: #1b47b0; }
    .btn:disabled { opacity: .55; cursor: not-allowed; }
    .btn--light { border: 1px solid #e3e8f3; background: #fff; color: #14213d; }
    .btn--light:hover:not(:disabled) { background: #f4f7fd; }
    .btn--danger { background: #d93025; }
    .btn--danger:hover:not(:disabled) { background: #b3261b; }
    .btn--danger-light { border: 1px solid #f3c2bd; background: #fff; color: #d93025; }
    .btn--danger-light:hover:not(:disabled) { background: #fdecea; }

    a.btn { text-decoration: none; }


    @media (max-width: 560px) {
      .overlay { padding: 8px; }
      .dialog { padding: 18px 16px 22px; }
      .sent { margin-left: 0; }
      .actions { flex-direction: column-reverse; }
      .btn { width: 100%; }
    }
  `,
})
export class RequestDecisionDialogComponent implements OnInit {
  private readonly api = inject(RequestService);
  private readonly document = inject(DOCUMENT);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly requestId = input.required<number>();

  readonly decided = output<void>();
  readonly closed = output<void>();

  readonly details = signal<RequestDetails | null>(null);
  readonly loading = signal(true);
  readonly loadError = signal<'notFound' | 'failed' | null>(null);

  readonly intent = signal<Intent | null>(null);
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);
  readonly banner = signal<string | null>(null);

  readonly note = new FormControl('', { nonNullable: true, validators: [Validators.maxLength(1000)] });

  readonly title = computed(() => {
    const d = this.details();
    if (!d) return 'Zahtjev';
    return d.listing.listingType === 'Rent' ? 'Zahtjev za najam' : 'Zahtjev za kupovinu';
  });

  private readonly router = inject(Router);

  readonly contractOpen = signal(false);

  readonly saleOpen = signal(false);

  readonly saleInitial = computed<SaleInitial>(() => {
    const d = this.details();
    return { price: d ? String(d.listing.price) : '', currencyId: null, currencyCode: d?.listing.currencyCode ?? null };
  });

  onSaleCreated(id: number): void {
    this.decided.emit();
    this.router.navigate(['/contracts/sales', id]);
  }

  closeSaleDialog(): void {
    this.saleOpen.set(false);
    this.document.body.style.overflow = 'hidden'; // the sale form unlocked the page scroll, this dialog is still open
  }

  agreementLink(d: RequestDetails): (string | number)[] {
    return d.listing.listingType === 'Sale' ? ['/contracts/sales', d.contractId!] : ['/contracts', d.contractId!];
  }

  constructor() {
    const opener = this.document.activeElement as HTMLElement | null;
    this.document.body.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.document.body.style.overflow = '';
      opener?.focus?.(); 
    });
    afterNextRender(() => (this.host.nativeElement.querySelector('#dec-close') as HTMLElement | null)?.focus());
  }

  ngOnInit(): void {
    this.reload();
  }

  reload(): void {
    this.loadError.set(null);
    this.api.getById(this.requestId()).subscribe({
      next: (d) => {
        this.details.set(d);
        this.loading.set(false);
      },
      error: (err: HttpErrorResponse) => {
        this.loading.set(false);
        if (!this.details()) this.loadError.set(err.status === 404 ? 'notFound' : 'failed');
      },
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.contractOpen() || this.saleOpen()) return; // the open form handles its own Escape
    this.close();
  }

  close(): void {
    if (!this.submitting()) this.closed.emit();
  }

  /** Keeps  inside the dialog while it is open. */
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

  ask(intent: Intent): void {
    this.error.set(null);
    this.banner.set(null);
    this.note.markAsTouched();
    if (this.note.invalid) return;

    this.intent.set(intent);
    setTimeout(() => this.host.nativeElement.querySelector('#dec-confirm-btn')?.focus());
  }

  confirm(): void {
    const intent = this.intent();
    if (!intent || this.submitting()) return;

    const note = this.note.value.trim() || null;
    const call$ = intent === 'accept' ? this.api.accept(this.requestId(), note) : this.api.reject(this.requestId(), note);

    this.submitting.set(true);
    this.error.set(null);

    call$.subscribe({
      next: () => {
        this.submitting.set(false);
        this.intent.set(null);
        this.note.reset('');
        this.banner.set(
          intent === 'accept' ? 'Zahtjev je prihvaćen. Oglas je sada rezervisan.' : 'Zahtjev je odbijen.',
        );
        this.decided.emit();
        this.reload(); 
      },
      error: (err: HttpErrorResponse) => {
        this.submitting.set(false);
        this.intent.set(null);
        this.error.set(this.messageFor(err));

        if (err.status === 400 || err.status === 404 || err.status === 409) {
          this.decided.emit();
          this.reload();
        }
      },
    });
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';

    const fieldMessage = Object.values(extractFieldErrors(err)).flat()[0];
    const fromServer = fieldMessage ?? err.error?.detail ?? err.error?.message ?? err.error?.title;

    if (err.status === 404) return 'Zahtjev više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Zahtjev je u međuvremenu izmijenjen. Provjerite novo stanje i pokušajte ponovo.';
    return fromServer ?? 'Radnja nije uspjela. Pokušajte ponovo.';
  }

  statusLabel(status: RequestStatus): string {
    return REQUEST_STATUS_LABELS[status];
  }

  statusHint(status: RequestStatus): string {
    return RECEIVED_STATUS_HINTS[status];
  }

  isPublic(d: RequestDetails): boolean {
    return d.listing.status === 'Active' || d.listing.status === 'Reserved';
  }

  typeLabel(d: RequestDetails): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === d.listing.propertyType)?.label ?? d.listing.propertyType;
  }

  price(d: RequestDetails): string {
    const n = d.listing.price.toLocaleString('bs-BA', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    return `${n} ${CURRENCY_LABELS[d.listing.currencyCode] ?? d.listing.currencyCode}`;
  }

  sentOn(d: RequestDetails): string {
    return formatTimestamp(d.createdAtUtc);
  }

  answeredOn(d: RequestDetails): string {
    return d.respondedAtUtc ? formatTimestamp(d.respondedAtUtc) : '';
  }

  period(d: RequestDetails): string {
    if (!d.desiredStartDate || !d.desiredEndDate) return '';
    const days = daysBetween(d.desiredStartDate, d.desiredEndDate);
    return `${formatDateOnly(d.desiredStartDate)} – ${formatDateOnly(d.desiredEndDate)} (${days} ${days % 10 === 1 && days % 100 !== 11 ? 'dan' : 'dana'})`;
  }

  initials(name: string): string {
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w.charAt(0).toUpperCase()).join('');
  }

  avatar(p: RequestParty): string | null {
    return mediaUrl(p.profileImageUrl);
  }

  memberSince(p: RequestParty): string {
    const d = parseUtc(p.memberSinceUtc);
    return Number.isNaN(d.getTime()) ? '' : `Član od ${String(d.getMonth() + 1).padStart(2, '0')}.${d.getFullYear()}.`;
  }

  hideBroken(event: Event): void {
    (event.target as HTMLElement).style.visibility = 'hidden';
  }

  /** The form opens with the period from the request and the price and currency from the listing. */

  readonly contractInitial = computed<TermsInitial>(() => {
    const d = this.details();
    return {
      start: d?.desiredStartDate ?? '',
      end: d?.desiredEndDate ?? '',
      amount: d ? String(d.listing.price) : '',
      currencyId: null,
      currencyCode: d?.listing.currencyCode ?? null,
      deposit: '', // empty: the server takes the deposit from the listing
    };
  });

  onContractCreated(id: number): void {
    this.decided.emit();
    this.router.navigate(['/contracts', id]);
  }

  closeContractDialog(): void {
    this.contractOpen.set(false);
    this.document.body.style.overflow = 'hidden'; // the contract form unlocked the page scroll, this dialog is still open
  }
}