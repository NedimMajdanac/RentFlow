import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, catchError, map, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatDateOnly, formatTimestamp, parseUtc, plural } from '../../../core/utils/date-utils';
import { mediaUrl } from '../../../core/utils/media-url';
import { formatMoney } from '../../../core/utils/money';
import { IconComponent } from '../../../shared/ui/icon.component';
import { PROPERTY_TYPE_OPTIONS } from '../../properties/property.models';
import { RequestParty } from '../../requests/request.models';
import {
  CONTRACT_STATUS_LABELS,
  ContractActionResult,
  ContractDetails,
  ContractStatus,
  TermsInitial,
} from '../contract.models';
import { ContractService } from '../services/contract.service';
import { ContractTermsDialogComponent } from '../terms/contract-terms-dialog.component';
import { ContractDocumentCardComponent } from '../document/contract-document-card.component';
import { viewChild } from '@angular/core'; // add to the existing '@angular/core' import
import { ContractPaymentsComponent } from '../../transactions/contract-payments/contract-payments.component';


type Action = 'activate' | 'complete' | 'terminate';

interface ConfirmState {
  action: Action;
  title: string;
  text: string;
  label: string;
  danger: boolean;
}

const FALLBACK_GRADIENT = 'linear-gradient(135deg, #b9cdf3, #5b7fc7)';

@Component({
  selector: 'app-contract-details',
  standalone: true,
  imports: [RouterLink, IconComponent, ContractTermsDialogComponent, ContractDocumentCardComponent, ContractPaymentsComponent],
  templateUrl: './contract-details.component.html',
  styleUrl: './contract-details.component.css',
})
export class ContractDetailsComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly api = inject(ContractService);

  readonly details = signal<ContractDetails | null>(null);
  readonly loading = signal(true);
  readonly error = signal<'notFound' | 'failed' | null>(null);

  readonly editOpen = signal(false);
  readonly confirm = signal<ConfirmState | null>(null);
  readonly statusBusy = signal(false);
  readonly actionError = signal<string | null>(null);
  readonly toast = signal<{ text: string; kind: 'success' | 'error' } | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  private currentId = 0;
  private readonly load$ = new Subject<number>();

  private readonly paymentsPanel = viewChild(ContractPaymentsComponent);


  readonly initial = computed<TermsInitial>(() => {
    const d = this.details();
    return {
      start: d?.startDate ?? '',
      end: d?.endDate ?? '',
      amount: d ? String(d.amount) : '',
      currencyId: d?.currencyId ?? null,
      currencyCode: d?.currencyCode ?? null,
      deposit: d?.deposit == null ? '' : String(d.deposit),
    };
  });

  readonly activationBlocked = computed(() => {
    const d = this.details();
    return !!d && d.status === 'Draft' && d.isLandlord && !d.canActivate;
  });

  constructor() {
    this.load$
      .pipe(
        tap(() => {
          this.details.set(null);
          this.error.set(null);
          this.loading.set(true);
          this.editOpen.set(false);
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

  onSaved(): void {
    this.editOpen.set(false);
    this.reload();
    this.showToast('Promjene su sačuvane.', 'success');
  }

  ask(action: Action): void {
    const d = this.details();
    if (!d) return;
    this.actionError.set(null);

    if (action === 'activate') {
      this.confirm.set({
        action,
        title: 'Aktivirati ugovor?',
        text: 'Aktivacijom ugovor stupa na snagu, a oglas postaje iznajmljen. Uslovi se poslije toga ne mogu mijenjati.',
        label: 'Aktiviraj ugovor',
        danger: false,
      });
    } else if (action === 'complete') {
      this.confirm.set({
        action,
        title: 'Završiti najam?',
        text: 'Najam je istekao. Završetkom se ugovor zatvara i oglas se zatvara.',
        label: 'Završi najam',
        danger: false,
      });
    } else {
      this.confirm.set({
        action,
        title: 'Raskinuti ugovor?',
        text:
          d.status === 'Draft'
            ? 'Raskidom ugovora u pripremi zahtjev se otkazuje, a oglas ponovo postaje dostupan.'
            : 'Raskidom aktivnog najma ugovor prestaje važiti, a oglas se zatvara. Ovo se ne može poništiti.',
        label: 'Raskini ugovor',
        danger: true,
      });
    }
  }

  cancelConfirm(): void {
    if (!this.statusBusy()) this.confirm.set(null);
  }

  confirmAction(): void {
    const c = this.confirm();
    if (!c || this.statusBusy()) return;

    const id = this.currentId;
    const call$ =
      c.action === 'activate' ? this.api.activate(id) : c.action === 'complete' ? this.api.complete(id) : this.api.terminate(id);

    this.statusBusy.set(true);
    this.actionError.set(null);

    call$.subscribe({
      next: (_res: ContractActionResult) => {
        this.statusBusy.set(false);
        this.confirm.set(null);
        this.showToast(
          c.action === 'activate' ? 'Ugovor je aktiviran.' : c.action === 'complete' ? 'Najam je završen.' : 'Ugovor je raskinut.',
          'success',
        );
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
    if (err.status === 404) return 'Ugovor više ne postoji.';
    if (err.status === 409) return fromServer ?? 'Ugovor je u međuvremenu izmijenjen. Osvježeno je novo stanje.';
    return fromServer ?? 'Radnja nije uspjela. Pokušajte ponovo.';
  }

  private showToast(text: string, kind: 'success' | 'error'): void {
    clearTimeout(this.toastTimer);
    this.toast.set({ text, kind });
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  statusLabel(status: ContractStatus): string {
    return CONTRACT_STATUS_LABELS[status];
  }

  /** What the status means for the person looking at the page. */
  statusText(d: ContractDetails): string {
    switch (d.status) {
      case 'Draft':
        return d.isLandlord
          ? 'Ugovor je u pripremi. Provjerite uslove i aktivirajte ga kad se dogovorite.'
          : 'Zakupodavac priprema ugovor. Bit ćete obaviješteni kad bude aktiviran.';
      case 'Active':
        return 'Najam je u toku.';
      case 'Completed':
        return 'Najam je završen.';
      default:
        return 'Ugovor je raskinut.';
    }
  }

  image(d: ContractDetails): string {
    const url = mediaUrl(d.property.mainImageUrl);
    return url ? `url("${url}"), ${FALLBACK_GRADIENT}` : FALLBACK_GRADIENT;
  }

  typeLabel(d: ContractDetails): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === d.property.propertyType)?.label ?? d.property.propertyType;
  }

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  date(value: string | null): string {
    return value ? formatDateOnly(value) : '';
  }

  created(d: ContractDetails): string {
    return formatTimestamp(d.createdAtUtc);
  }

  duration(d: ContractDetails): string {
    if (d.durationDays === null || d.durationMonths === null) return '';
    const days = d.durationDays;
    const months = d.durationMonths;
    return `${months} ${plural(months, 'mjesec', 'mjeseca', 'mjeseci')} (${days} ${plural(days, 'dan', 'dana', 'dana')})`;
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
}