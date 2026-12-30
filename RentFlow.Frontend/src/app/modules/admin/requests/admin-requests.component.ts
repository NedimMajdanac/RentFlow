import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { buildPageItems } from '../../../core/utils/pager';
import { REQUEST_STATUS_LABELS, REQUEST_STATUS_OPTIONS, RequestStatus } from '../../requests/request.models';
import { AdminRequest } from '../admin.models';
import { AdminRequestService } from '../services/admin-request.service';
import { AdminAction, actionTexts } from '../shared/admin-actions';
import { actionErrorMessage, isStale, listErrorMessage } from '../shared/admin-errors';
import { hasActions, periodText } from '../shared/admin-format';
import { REQUEST_KIND_LABELS } from '../shared/admin-labels';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-admin-requests',
  standalone: false,
  templateUrl: './admin-requests.component.html',
  styleUrls: ['../users/admin-users.component.css', '../shared/admin-lists.css'],
})
export class AdminRequestsComponent {
  private readonly api = inject(AdminRequestService);

  readonly pills = REQUEST_STATUS_OPTIONS;

  readonly items = signal<AdminRequest[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly status = signal<RequestStatus | ''>('');
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);

  readonly pending = signal<{ request: AdminRequest; action: AdminAction } | null>(null);
  readonly busy = signal(false);
  readonly actionError = signal<string | null>(null);
  readonly toast = signal<string | null>(null);
  private toastTimer?: ReturnType<typeof setTimeout>;

  readonly dialog = computed(() => {
    const p = this.pending();
    return p ? { ...actionTexts(p.action), subject: `${p.request.listingTitle} · ${p.request.requesterName}` } : null;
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
              this.error.set(listErrorMessage(err, 'Zahtjevi se nisu mogli učitati.'));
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

  setStatus(status: RequestStatus | ''): void {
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

  ask(request: AdminRequest, action: 'reject-request' | 'cancel-request'): void {
    this.actionError.set(null);
    this.pending.set({ request, action });
  }

  cancelAsk(): void {
    if (!this.busy()) this.pending.set(null);
  }

  confirm(note: string | null): void {
    const p = this.pending();
    if (!p || this.busy()) return;

    const call$ = p.action === 'reject-request' ? this.api.reject(p.request.id, note) : this.api.cancel(p.request.id);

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
        this.actionError.set(actionErrorMessage(err, 'Zahtjev više ne postoji.'));
        if (isStale(err)) this.reload$.next();
      },
    });
  }

  private showToast(text: string): void {
    clearTimeout(this.toastTimer);
    this.toast.set(text);
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  statusLabel(r: AdminRequest): string {
    return REQUEST_STATUS_LABELS[r.status];
  }

  kindLabel(r: AdminRequest): string {
    return REQUEST_KIND_LABELS[r.listingType];
  }

  period(r: AdminRequest): string {
    return periodText(r.desiredStartDate, r.desiredEndDate);
  }

  sent(r: AdminRequest): string {
    return formatTimestamp(r.createdAtUtc);
  }

  hasActions(r: AdminRequest): boolean {
    return hasActions(r.canReject, r.canCancel);
  }
}