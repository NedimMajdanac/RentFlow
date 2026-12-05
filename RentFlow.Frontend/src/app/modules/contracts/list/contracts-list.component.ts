import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { daysBetween, formatDateOnly, plural } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { mediaUrl } from '../../../core/utils/media-url';
import { PROPERTY_TYPE_OPTIONS, ListingKind } from '../../properties/property.models';
import {
  CONTRACT_STATUS_HINTS,
  CONTRACT_STATUS_LABELS,
  ContractListItem,
  ContractRole,
  ContractStatus,
  ContractSummary,
} from '../contract.models';
import { ContractService } from '../services/contract.service';

const PAGE_SIZE = 8;
const FALLBACK_GRADIENT = 'linear-gradient(135deg, #b9cdf3, #5b7fc7)';

interface Pill {
  key: ContractStatus | '';
  label: string;
  count: number | undefined;
}

@Component({
  selector: 'app-contracts-list',
  standalone: true,
  imports: [RouterLink],
  templateUrl: './contracts-list.component.html',
  styleUrl: './contracts-list.component.css',
})
export class ContractsListComponent implements OnInit {
  private readonly api = inject(ContractService);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly propertyId = input<number | null>(null);
  readonly showRole = input(true);

  readonly items = signal<ContractListItem[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly status = signal<ContractStatus | ''>('');
  readonly role = signal<ContractRole>('Any');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly summary = signal<ContractSummary | null>(null);

  readonly pills = computed<Pill[]>(() => {
    const s = this.summary();
    return [
      { key: '', label: 'Svi', count: s?.total },
      { key: 'Draft', label: 'U pripremi', count: s?.draft },
      { key: 'Active', label: 'Aktivni', count: s?.active },
      { key: 'Completed', label: 'Završeni', count: s?.completed },
      { key: 'Terminated', label: 'Raskinuti', count: s?.terminated },
    ];
  });

  readonly filtered = computed(() => this.status() !== '' || this.role() !== 'Any');
  readonly showEmptyAll = computed(() => !this.loading() && !this.error() && this.total() === 0 && !this.filtered());
  readonly showNoResults = computed(() => !this.loading() && !this.error() && this.total() === 0 && this.filtered());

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

  readonly type = input<ListingKind | null>(null);
  readonly embedded = input(false);

  constructor() {
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api
            .mine({
              status: this.status(),
              type: this.type(),
              role: this.role(),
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
    this.api.summary(this.propertyId(), this.type()).subscribe({
      next: (s) => this.summary.set(s),
      error: () => {}, 
    });
  }

  setStatus(key: ContractStatus | ''): void {
    if (key === this.status()) return;
    this.status.set(key);
    this.page.set(1);
    this.reload$.next();
  }

  onRole(event: Event): void {
    this.role.set((event.target as HTMLSelectElement).value as ContractRole);
    this.page.set(1);
    this.reload$.next();
  }

  clearFilters(): void {
    this.status.set('');
    this.role.set('Any');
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
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Ugovori se nisu mogli učitati.';
  }

  image(c: ContractListItem): string {
    const url = mediaUrl(c.property.mainImageUrl);
    return url ? `url("${url}"), ${FALLBACK_GRADIENT}` : FALLBACK_GRADIENT;
  }

  statusLabel(status: ContractStatus): string {
    return CONTRACT_STATUS_LABELS[status];
  }

  statusHint(status: ContractStatus): string {
    return CONTRACT_STATUS_HINTS[status];
  }

  typeLabel(c: ContractListItem): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === c.property.propertyType)?.label ?? c.property.propertyType;
  }

  money(amount: number, code: string): string {
    return formatMoney(amount, code);
  }

  period(c: ContractListItem): string {
    if (!c.endDate) return formatDateOnly(c.startDate);
    const days = daysBetween(c.startDate, c.endDate);
    return `${formatDateOnly(c.startDate)} – ${formatDateOnly(c.endDate)} (${days} ${plural(days, 'dan', 'dana', 'dana')})`;
  }
}