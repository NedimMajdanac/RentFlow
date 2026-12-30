import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { buildPageItems } from '../../../core/utils/pager';
import { ListingStatus } from '../../listings/listing.models';
import { PROPERTY_TYPE_OPTIONS } from '../../properties/property.models';
import { AdminListing } from '../admin.models';
import { AdminListingService } from '../services/admin-listing.service';
import { AdminAction, actionTexts } from '../shared/admin-actions';
import { actionErrorMessage, isStale, listErrorMessage } from '../shared/admin-errors';
import { hasActions, priceText } from '../shared/admin-format';
import { LISTING_KIND_LABELS, LISTING_STATUS_LABELS, LISTING_STATUS_PILLS } from '../shared/admin-labels';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-admin-listings',
  standalone: false,
  templateUrl: './admin-listings.component.html',
  styleUrls: ['../users/admin-users.component.css', '../shared/admin-lists.css'],
})
export class AdminListingsComponent {
  private readonly api = inject(AdminListingService);

  readonly pills = LISTING_STATUS_PILLS;

  readonly items = signal<AdminListing[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly status = signal<ListingStatus | ''>('');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);

  readonly pending = signal<{ listing: AdminListing; action: AdminAction } | null>(null);
  readonly busy = signal(false);
  readonly actionError = signal<string | null>(null);
  readonly toast = signal<string | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  readonly dialog = computed(() => {
    const p = this.pending();
    return p ? { ...actionTexts(p.action), subject: `${p.listing.title} · ${p.listing.ownerName}` } : null;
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
          this.api.list(this.status(), this.page(), PAGE_SIZE).pipe(
            catchError((err: HttpErrorResponse) => {
              this.error.set(listErrorMessage(err, 'Oglasi se nisu mogli učitati.'));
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

    this.reload$.next();
  }

  retry(): void {
    this.reload$.next();
  }

  setStatus(status: ListingStatus | ''): void {
    if (status === this.status()) return;
    this.status.set(status);
    this.page.set(1);
    this.reload$.next();
  }

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  ask(listing: AdminListing, action: 'unpublish-listing' | 'close-listing'): void {
    this.actionError.set(null);
    this.pending.set({ listing, action });
  }

  cancelAsk(): void {
    if (!this.busy()) this.pending.set(null);
  }

  confirm(): void {
    const p = this.pending();
    if (!p || this.busy()) return;

    const call$ = p.action === 'unpublish-listing' ? this.api.unpublish(p.listing.id) : this.api.close(p.listing.id);

    this.busy.set(true);
    this.actionError.set(null);

    call$.subscribe({
      next: () => {
        this.busy.set(false);
        this.pending.set(null);
        this.showToast(actionTexts(p.action).success);
        this.reload$.next();
      },
      error: (err: HttpErrorResponse) => {
        this.busy.set(false);
        this.actionError.set(actionErrorMessage(err, 'Oglas više ne postoji.'));
        if (isStale(err)) this.reload$.next();
      },
    });
  }

  private showToast(text: string): void {
    clearTimeout(this.toastTimer);
    this.toast.set(text);
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  statusLabel(l: AdminListing): string {
    return LISTING_STATUS_LABELS[l.status];
  }

  kindLabel(l: AdminListing): string {
    return LISTING_KIND_LABELS[l.listingType];
  }

  typeLabel(l: AdminListing): string {
    return PROPERTY_TYPE_OPTIONS.find((t) => t.value === l.propertyType)?.label ?? l.propertyType;
  }

  price(l: AdminListing): string {
    return priceText(l.price, l.currencyCode, l.listingType);
  }

  created(l: AdminListing): string {
    return formatTimestamp(l.createdAtUtc);
  }

  hasActions(l: AdminListing): boolean {
    return hasActions(l.canUnpublish, l.canClose);
  }
}