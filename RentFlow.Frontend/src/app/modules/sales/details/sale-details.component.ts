import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, map, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatDateOnly, formatTimestamp, parseUtc } from '../../../core/utils/date-utils';
import { mediaUrl } from '../../../core/utils/media-url';
import { formatMoney } from '../../../core/utils/money';
import { IconComponent } from '../../../shared/ui/icon.component';
import { ContractStatus } from '../../contracts/contract.models';
import { PROPERTY_TYPE_OPTIONS } from '../../properties/property.models';
import { RequestParty } from '../../requests/request.models';
import { CompleteSaleDialogComponent } from '../complete/complete-sale-dialog.component';
import { SalePriceDialogComponent } from '../price/sale-price-dialog.component';
import { SALE_STATUS_LABELS, SaleDetails, SaleInitial } from '../sale.models';
import { SaleService } from '../services/sale.service';
import { ContractDocumentCardComponent } from '../../contracts/document/contract-document-card.component';
import { viewChild } from '@angular/core'; // add to the existing '@angular/core' import
import { ContractPaymentsComponent } from '../../transactions/contract-payments/contract-payments.component';
import { ContractPayments } from '../../transactions/transaction.models';

type Action = 'activate' | 'terminate';

interface ConfirmState {
  action: Action;
  title: string;
  text: string;
  label: string;
  danger: boolean;
}

const FALLBACK_GRADIENT = 'linear-gradient(135deg, #b9cdf3, #5b7fc7)';

@Component({
  selector: 'app-sale-details',
  standalone: true,
  imports: [RouterLink, IconComponent, SalePriceDialogComponent, CompleteSaleDialogComponent, ContractDocumentCardComponent, ContractPaymentsComponent],
  templateUrl: './sale-details.component.html',
  styleUrl: '../../contracts/details/contract-details.component.css',
})
export class SaleDetailsComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(SaleService);

  readonly details = signal<SaleDetails | null>(null);
  readonly loading = signal(true);
  readonly error = signal<'notFound' | 'failed' | null>(null);

  readonly editOpen = signal(false);
  readonly completeOpen = signal(false);
  readonly confirm = signal<ConfirmState | null>(null);
  readonly statusBusy = signal(false);
  readonly actionError = signal<string | null>(null);
  readonly toast = signal<{ text: string; kind: 'success' | 'error' } | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  private currentId = 0;
  private readonly load$ = new Subject<number>();

  private readonly paymentsPanel = viewChild(ContractPaymentsComponent);
  readonly payments = signal<ContractPayments | null>(null);

  readonly initial = computed<SaleInitial>(() => {
    const d = this.details();
    return { price: d ? String(d.price) : '', currencyId: d?.currencyId ?? null, currencyCode: d?.currencyCode ?? null };
  });

  readonly canEditPrice = computed(() => {
    const d = this.details();
    return !!d && d.canEdit && d.listingNegotiable;
  });

  readonly activationBlocked = computed(() => {
    const d = this.details();
    return !!d && d.status === 'Draft' && d.isSeller && !d.canActivate;
  });

  readonly priceDiffers = computed(() => {
    const d = this.details();
    return !!d && (d.price !== d.listingPrice || d.currencyCode !== d.listingCurrencyCode);
  });

  constructor() {
    this.load$
      .pipe(
        tap(() => {
          this.details.set(null);
          this.error.set(null);
          this.loading.set(true);
          this.editOpen.set(false);
          this.completeOpen.set(false);
          this.confirm.set(null);
        }),
        switchMap((id) => {
          if (!Number.isInteger(id) || id <= 0) {
            this.error.set('notFound');
            return of(null);
          }
          return this.api.getById(id).pipe(
            catchError((err: HttpErrorResponse) => {
              this.error.set(err.status === 404 ? 'notFound' : 'failed');
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((d) => {
        this.loading.set(false);
        if (d) this.details.set(d);
      });

    this.route.paramMap.pipe(map((p) => Number(p.get('id'))), takeUntilDestroyed()).subscribe((id) => {
      this.currentId = id;
      this.load$.next(id);
    });
  }

  retry(): void {
    this.load$.next(this.currentId);
  }

  reload(): void {
    this.paymentsPanel()?.reload();
    this.api.getById(this.currentId).subscribe({
      next: (d) => this.details.set(d),
      error: () => {},
    });
  }

  onPriceSaved(): void {
    this.editOpen.set(false);
    this.reload();
    this.showToast('Promjene su sačuvane.', 'success');
  }

  onCompleted(): void {
    this.completeOpen.set(false);
    this.reload(); // the page shows the transaction date and the "Sold" status
    this.showToast('Prodaja je evidentirana. Nekretnina je prodana.', 'success');
  }

  ask(action: Action): void {
    const d = this.details();
    if (!d) return;
    this.actionError.set(null);

    this.confirm.set(
      action === 'activate'
        ? {
            action,
            title: 'Potvrditi potpisivanje ugovora?',
            text: 'Potvrdom se bilježi da je ugovor o kupoprodaji potpisan. Cijena se poslije toga ne može mijenjati, a nekretnina ostaje rezervisana do evidentiranja prodaje.',
            label: 'Potvrdi potpisivanje',
            danger: false,
          }
        : {
            action,
            title: 'Raskinuti dogovor o prodaji?',
            text:
              d.status === 'Draft'
                ? 'Raskidom se zahtjev za kupovinu otkazuje, a oglas ponovo postaje dostupan.'
                : 'Raskidom potpisanog ugovora prodaja se otkazuje, a oglas ponovo postaje dostupan. Ovo se ne može poništiti.',
            label: 'Raskini dogovor',
            danger: true,
          },
    );
  }

  cancelConfirm(): void {
    if (!this.statusBusy()) this.confirm.set(null);
  }

  confirmAction(): void {
    const c = this.confirm();
    if (!c || this.statusBusy()) return;

    const call$ = c.action === 'activate' ? this.api.activate(this.currentId) : this.api.terminate(this.currentId);

    this.statusBusy.set(true);
    this.actionError.set(null);

    call$.subscribe({
      next: () => {
        this.statusBusy.set(false);
        this.confirm.set(null);
        this.showToast(c.action === 'activate' ? 'Potpisivanje je potvrđeno.' : 'Dogovor je raskinut.', 'success');
        this.reload();
      },
      error: (err: HttpErrorResponse) => {
        this.statusBusy.set(false);
        this.confirm.set(null);
        this.actionError.set(this.errorMessage(err));
        this.reload(); // the data may have changed, so the buttons must match the real state
      },
    });
  }

  private errorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Pokušajte ponovo.';
    const fieldMessage = Object.values(extractFieldErrors(err)).flat()[0];
    const fromServer = fieldMessage ?? err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 404) return 'Prodaja više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Prodaja je u međuvremenu izmijenjena. Osvježeno je novo stanje.';
    return fromServer ?? 'Radnja nije uspjela. Pokušajte ponovo.';
  }

  private showToast(text: string, kind: 'success' | 'error'): void {
    clearTimeout(this.toastTimer);
    this.toast.set({ text, kind });
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  statusLabel(status: ContractStatus): string {
    return SALE_STATUS_LABELS[status];
  }

  statusText(d: SaleDetails): string {
    switch (d.status) {
      case 'Draft':
        return d.isSeller
          ? 'Dogovor je u pripremi. Provjerite cijenu i potvrdite potpisivanje kad se ugovor potpiše.'
          : 'Prodavac priprema ugovor o kupoprodaji.';
      case 'Active':
        return d.isSeller
          ? 'Ugovor je potpisan. Kad nekretnina bude predana kupcu, evidentirajte datum transakcije.'
          : 'Ugovor je potpisan. Čeka se evidentiranje prodaje.';
      case 'Completed':
        return `Prodaja je završena ${d.transactionDate ? formatDateOnly(d.transactionDate) : ''}.`.replace(' .', '.');
      default:
        return 'Dogovor je raskinut.';
    }
  }

  propertyStatus(d: SaleDetails): string {
    switch (d.status) {
      case 'Completed':
        return 'Prodano';
      case 'Terminated':
        return 'Ponovo dostupno';
      default:
        return 'Rezervisano';
    }
  }

  image(d: SaleDetails): string {
    const url = mediaUrl(d.property.mainImageUrl);
    return url ? `url("${url}"), ${FALLBACK_GRADIENT}` : FALLBACK_GRADIENT;
  }

  typeLabel(d: SaleDetails): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === d.property.propertyType)?.label ?? d.property.propertyType;
  }

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  date(value: string | null): string {
    return value ? formatDateOnly(value) : '';
  }

  created(d: SaleDetails): string {
    return formatTimestamp(d.createdAtUtc);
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
  readonly missingPayment = computed(() => {
    const d = this.details();
    const p = this.payments();
    if (!d || !p || d.status !== 'Active') return null;

    const missing = Math.round((p.summary.agreed - p.summary.paid) * 100) / 100;
      return missing > 0 ? missing : null;
  });
}