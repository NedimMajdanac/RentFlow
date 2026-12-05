import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { daysBetween, formatDateOnly, formatTimestamp } from '../../../core/utils/date-utils';
import { mediaUrl } from '../../../core/utils/media-url';
import { LISTING_KIND_OPTIONS, ListingKind, PROPERTY_TYPE_OPTIONS } from '../../properties/property.models';
import {
  RECEIVED_STATUS_HINTS,
  REQUEST_STATUS_LABELS,
  ReceivedRequest,
  RequestStatus,
  RequestSummary,
} from '../request.models';
import { RequestService } from '../services/request.service';
import { RequestDecisionDialogComponent } from './request-decision-dialog.component';

const PAGE_SIZE = 8;
const KIND_LABELS: Record<ListingKind, string> = { Rent: 'Iznajmljivanje', Sale: 'Prodaja' };

interface Pill {
  key: RequestStatus | '';
  label: string;
  count: number | undefined;
}

@Component({
  selector: 'app-received-requests',
  standalone: true,
  imports: [RouterLink, RequestDecisionDialogComponent],
  templateUrl: './received-requests.component.html',
  styleUrl: './received-requests.component.css',
})
export class ReceivedRequestsComponent implements OnInit {
  private readonly api = inject(RequestService);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly propertyId = input<number | null>(null);

  readonly pendingChange = output<number>();
  readonly decided = output<void>();

  readonly items = signal<ReceivedRequest[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly status = signal<RequestStatus | ''>('');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly summary = signal<RequestSummary | null>(null);
  readonly selectedId = signal<number | null>(null);

  readonly pills = computed<Pill[]>(() => {
    const s = this.summary();
    return [
      { key: '', label: 'Svi', count: s?.total },
      { key: 'Pending', label: 'Na čekanju', count: s?.pending },
      { key: 'Accepted', label: 'Prihvaćeni', count: s?.accepted },
      { key: 'Rejected', label: 'Odbijeni', count: s?.rejected },
      { key: 'Cancelled', label: 'Otkazani', count: s?.cancelled },
    ];
  });

  readonly showEmptyAll = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.status() === '',
  );
  readonly showNoResults = computed(
    () => !this.loading() && !this.error() && this.total() === 0 && this.status() !== '',
  );

  readonly pageItems = computed<(number | '…')[]>(() => {
    const total = this.totalPages();
    const current = this.page();
    if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1);

    const items: (number | '…')[] = [1];
    const start = Math.max(2, current - 1);
    const end = Math.min(total - 1, current + 1);
    if (start > 2) items.push('…');
    for (let i = start; i <= end; i++) items.push(i);
    if (end < total - 1) items.push('…');
    items.push(total);
    return items;
  });

  private readonly reload$ = new Subject<void>();

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api
            .received({
              status: this.status(),
              propertyId: this.propertyId(),
              pageNumber: this.page(),
              pageSize: PAGE_SIZE,
            })
            .pipe(
              catchError((err: HttpErrorResponse) => {
                this.error.set(this.errorMessage(err));
                return of(null);
              }),
            ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.loading.set(false);
        if (!res) return;

        if (res.items.length === 0 && this.page() > 1) {
          this.page.set(Math.max(1, res.totalPages));
          this.reload$.next();
          return;
        }

        this.items.set(res.items);
        this.total.set(res.totalCount);
        this.totalPages.set(Math.max(1, res.totalPages));
      });
  }

  ngOnInit(): void {
    this.reload$.next();
    this.loadSummary();
  }

  retry(): void {
    this.reload$.next();
    this.loadSummary();
  }

  private loadSummary(): void {
    this.api.summary(this.propertyId()).subscribe({
      next: (s) => {
        this.summary.set(s);
        this.pendingChange.emit(s.pending);
      },
      error: () => {}, 
    });
  }

  setStatus(key: RequestStatus | ''): void {
    if (key === this.status()) return;
    this.status.set(key);
    this.page.set(1);
    this.reload$.next();
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    this.host.nativeElement.scrollIntoView?.({ behavior: 'smooth', block: 'start' });
  }

  private errorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Zahtjevi se nisu mogli učitati.';
  }

  open(r: ReceivedRequest): void {
    this.selectedId.set(r.id);
  }

  closeDialog(): void {
    this.selectedId.set(null);
  }

  onDecided(): void {
    this.reload$.next();
    this.loadSummary();
    this.decided.emit();
  }

  statusLabel(status: RequestStatus): string {
    return REQUEST_STATUS_LABELS[status];
  }

  statusHint(status: RequestStatus): string {
    return RECEIVED_STATUS_HINTS[status];
  }

  kindLabel(kind: ListingKind): string {
    return KIND_LABELS[kind];
  }

  typeLabel(r: ReceivedRequest): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === r.listing.propertyType)?.label ?? r.listing.propertyType;
  }

  sentOn(r: ReceivedRequest): string {
    return formatTimestamp(r.createdAtUtc);
  }

  period(r: ReceivedRequest): string {
    if (!r.desiredStartDate || !r.desiredEndDate) return '';
    const days = daysBetween(r.desiredStartDate, r.desiredEndDate);
    return `${formatDateOnly(r.desiredStartDate)} – ${formatDateOnly(r.desiredEndDate)} (${days} ${days % 10 === 1 && days % 100 !== 11 ? 'dan' : 'dana'})`;
  }

  initials(name: string): string {
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map((w) => w.charAt(0).toUpperCase()).join('');
  }

  avatar(r: ReceivedRequest): string | null {
    return mediaUrl(r.requester.profileImageUrl);
  }

  hideBroken(event: Event): void {
    (event.target as HTMLElement).style.visibility = 'hidden';
  }
  agreementLink(r: ReceivedRequest): (string | number)[] {
    return r.listing.listingType === 'Sale' ? ['/contracts/sales', r.contractId!] : ['/contracts', r.contractId!];
  }
}