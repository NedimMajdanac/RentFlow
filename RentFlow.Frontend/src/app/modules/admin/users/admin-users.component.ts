import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Subject, catchError, of, switchMap, tap } from 'rxjs';
import { extractFieldErrors } from '../../../core/http/api-error';
import { formatTimestamp } from '../../../core/utils/date-utils';
import { mediaUrl } from '../../../core/utils/media-url';
import { buildPageItems } from '../../../core/utils/pager';
import { AdminUser } from '../admin.models';
import { AdminUserService } from '../services/admin.service';
import { cityLabel, initials, roleLabel, statusLabel } from '../shared/user-format';

const PAGE_SIZE = 10;

/** The list of users with paging. Nothing else: no search, no sorting, no actions. Declared in AdminModule. */
@Component({
  selector: 'app-admin-users',
  standalone: false,
  templateUrl: './admin-users.component.html',
  styleUrl: './admin-users.component.css',
})
export class AdminUsersComponent {
  private readonly api = inject(AdminUserService);

  readonly items = signal<AdminUser[]>([]);
  readonly total = signal(0);
  readonly totalPages = signal(1);
  readonly page = signal(1);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly pageItems = computed(() => buildPageItems(this.totalPages(), this.page()));
  readonly showEmpty = computed(() => !this.loading() && !this.error() && this.total() === 0);

  private readonly reload$ = new Subject<void>();

  constructor() {
    // Each new request cancels the previous one, so a slow answer can never overwrite a newer one.
    this.reload$
      .pipe(
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap(() =>
          this.api.list(this.page(), PAGE_SIZE).pipe(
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

        // The page we were on no longer exists (users were removed meanwhile): go to the last existing one.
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

  goTo(page: number): void {
    if (page < 1 || page > this.totalPages() || page === this.page()) return;
    this.page.set(page);
    this.reload$.next();
    window.scrollTo?.({ top: 0, behavior: 'smooth' });
  }

  private errorMessage(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    if (err.status === 401 || err.status === 403 || err.status === 404) return 'Nemate pravo da vidite listu korisnika.';
    return Object.values(extractFieldErrors(err)).flat()[0] ?? 'Korisnici se nisu mogli učitati.';
  }

  // ---------- display helpers ----------
  initials(u: AdminUser): string {
    return initials(u.fullName);
  }

  avatar(u: AdminUser): string | null {
    return mediaUrl(u.profileImageUrl);
  }

  role(u: AdminUser): string {
    return roleLabel(u.isAdmin);
  }

  status(u: AdminUser): string {
    return statusLabel(u.isEnabled);
  }

  city(u: AdminUser): string {
    return cityLabel(u.city);
  }

  registered(u: AdminUser): string {
    return formatTimestamp(u.createdAtUtc);
  }

  hideBroken(event: Event): void {
    (event.target as HTMLElement).style.visibility = 'hidden';
  }
}