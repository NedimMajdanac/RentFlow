import { Component, ElementRef, HostListener, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl } from '@angular/forms';
import { catchError, debounceTime, of, switchMap, tap } from 'rxjs';
import { ActivityUser } from '../admin.models';
import { AdminActivityService } from '../services/admin-activity.service';
import { MIN_USER_SEARCH, SearchState, moveActive, searchState } from '../shared/activity-filters';

@Component({
  selector: 'app-activity-user-picker',
  standalone: false,
  template: `
    <label class="flabel" id="ap-label" [attr.for]="selected() ? null : 'ap-input'">Korisnik</label>

    @if (selected(); as u) {
      <div class="chip-user" tabindex="-1" role="group" aria-labelledby="ap-label">
        <span class="chip-user__text">
          <strong>{{ u.fullName }}</strong>
          @if (u.email) { <small>{{ u.email }}</small> }
        </span>
        <button type="button" class="chip-user__x" (click)="clear()" [attr.aria-label]="'Ukloni filter korisnika ' + u.fullName">✕</button>
      </div>
    } @else {
      <div class="picker">
        <input id="ap-input" type="text" role="combobox" autocomplete="off" [formControl]="text"
               placeholder="Ime, email ili ID korisnika" maxlength="100"
               aria-autocomplete="list" aria-labelledby="ap-label" aria-controls="ap-list"
               [attr.aria-expanded]="open()" [attr.aria-activedescendant]="activeId()"
               (keydown)="onKey($event)" (focus)="onFocus()" />

        @if (open()) {
          <ul id="ap-list" class="list" role="listbox" aria-label="Rezultati pretrage korisnika">
            @if (state() === 'short') {
              <li class="note" role="presentation">Unesite najmanje {{ min }} znaka.</li>
            } @else if (searching()) {
              <li class="note" role="presentation">Pretraga...</li>
            } @else if (failed()) {
              <li class="note note--error" role="presentation">Pretraga nije uspjela. Pokušajte ponovo.</li>
            } @else if (!results().length) {
              <li class="note" role="presentation">Nema korisnika za „{{ text.value.trim() }}“.</li>
            } @else {
              @for (u of results(); track u.id; let i = $index) {
                <li role="option" class="option" [id]="'ap-opt-' + i" [class.option--active]="i === active()"
                    [attr.aria-selected]="i === active()"
                    (mousedown)="$event.preventDefault()" (click)="pick(u)">
                  <strong>{{ u.fullName }}</strong>
                  <small>{{ u.email }} · ID {{ u.id }}</small>
                </li>
              }
            }
          </ul>
        }

        <span class="sr-only" aria-live="polite">{{ announcement() }}</span>
      </div>
    }
  `,
  styles: `
    :host { display: block; font-family: Inter, 'Segoe UI', system-ui, sans-serif; color: #14213d; }
    * { box-sizing: border-box; }
    .sr-only { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }
    .flabel { display: block; margin-bottom: 6px; color: #5d6b8a; font-size: 13px; font-weight: 700; }
    .picker { position: relative; }
    input { width: 100%; height: 44px; padding: 0 12px; border: 1px solid #e3e8f3; border-radius: 8px; background: #fff; color: #14213d; font: inherit; font-size: 15px; outline: none; transition: border-color .15s, box-shadow .15s; }
    input:focus { border-color: #2158d8; box-shadow: 0 0 0 3px rgba(33, 88, 216, .12); }

    .list { position: absolute; z-index: 20; top: calc(100% + 4px); left: 0; right: 0; max-height: 280px; margin: 0; padding: 4px; overflow-y: auto; list-style: none; border: 1px solid #e3e8f3; border-radius: 10px; background: #fff; box-shadow: 0 12px 32px rgba(15, 29, 59, .16); }
    .note { padding: 10px 12px; color: #5d6b8a; font-size: 14px; }
    .note--error { color: #d93025; }
    .option { display: flex; flex-direction: column; gap: 2px; padding: 9px 12px; border-radius: 8px; cursor: pointer; }
    .option strong { font-size: 14px; overflow-wrap: anywhere; }
    .option small { color: #5d6b8a; font-size: 12px; overflow-wrap: anywhere; }
    .option:hover, .option--active { background: #eef3fe; }

    .chip-user { display: flex; align-items: center; justify-content: space-between; gap: 10px; min-height: 44px; padding: 6px 8px 6px 12px; border: 1px solid #2158d8; border-radius: 8px; background: #f4f7fd; outline: none; }
    .chip-user:focus-visible { box-shadow: 0 0 0 3px rgba(33, 88, 216, .25); }
    .chip-user__text { display: flex; flex-direction: column; min-width: 0; }
    .chip-user__text strong { font-size: 14px; overflow-wrap: anywhere; }
    .chip-user__text small { color: #5d6b8a; font-size: 12px; overflow-wrap: anywhere; }
    .chip-user__x { flex: none; display: grid; place-items: center; width: 30px; height: 30px; border: 0; border-radius: 50%; background: #fff; color: #14213d; font-size: 13px; cursor: pointer; }
    .chip-user__x:hover { background: #e3e8f3; }
    .chip-user__x:focus-visible { outline: 3px solid rgba(33, 88, 216, .4); outline-offset: 1px; }
  `,
})
export class ActivityUserPickerComponent {
  private readonly api = inject(AdminActivityService);
  private readonly host = inject(ElementRef<HTMLElement>);

  readonly selected = input<ActivityUser | null>(null);
  readonly picked = output<ActivityUser | null>();

  readonly min = MIN_USER_SEARCH;
  readonly text = new FormControl('', { nonNullable: true });

  readonly state = signal<SearchState>('idle');
  readonly results = signal<ActivityUser[]>([]);
  readonly searching = signal(false);
  readonly failed = signal(false);
  readonly open = signal(false);
  readonly active = signal(-1);

  readonly activeId = computed(() => (this.open() && this.active() >= 0 ? `ap-opt-${this.active()}` : null));
  readonly announcement = computed(() => {
    if (!this.open() || this.searching() || this.state() !== 'ok' || this.failed()) return '';
    const n = this.results().length;
    return n === 0 ? 'Nema rezultata.' : `Pronađeno korisnika: ${n}.`;
  });

  constructor() {
    this.text.valueChanges
      .pipe(
        tap((value) => {
          const state = searchState(value);
          this.state.set(state);
          this.failed.set(false);
          this.active.set(-1);
          this.open.set(state !== 'idle');
          this.searching.set(state === 'ok');
          this.results.set([]);
        }),
        debounceTime(300),
        switchMap((value) =>
          searchState(value) === 'ok'
            ? this.api.searchUsers(value.trim()).pipe(
                catchError(() => {
                  this.failed.set(true);
                  return of(null);
                }),
              )
            : of(null),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((list) => {
        this.searching.set(false);
        if (!list) return;

        this.results.set(list);
        this.active.set(list.length ? 0 : -1);
      });
  }

  onFocus(): void {
    if (this.state() !== 'idle') this.open.set(true);
  }

  onKey(event: KeyboardEvent): void {
    const count = this.results().length;

    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp':
        if (this.state() === 'idle') return;
        event.preventDefault();
        this.open.set(true);
        this.active.set(moveActive(this.active(), event.key === 'ArrowDown' ? 1 : -1, count));
        break;

      case 'Enter': {
        const user = this.open() ? this.results()[this.active()] : undefined;
        if (user) {
          event.preventDefault();
          this.pick(user);
        }
        break;
      }

      case 'Escape':
        if (this.open()) {
          event.preventDefault();
          this.open.set(false);
        }
        break;
    }
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (this.open() && !this.host.nativeElement.contains(event.target as Node)) this.open.set(false);
  }

  pick(user: ActivityUser): void {
    this.text.setValue('', { emitEvent: false });
    this.results.set([]);
    this.state.set('idle');
    this.open.set(false);
    this.picked.emit(user);

    setTimeout(() => (this.host.nativeElement.querySelector('.chip-user') as HTMLElement | null)?.focus());
  }

  clear(): void {
    this.picked.emit(null);
    setTimeout(() => (this.host.nativeElement.querySelector('#ap-input') as HTMLElement | null)?.focus());
  }
}