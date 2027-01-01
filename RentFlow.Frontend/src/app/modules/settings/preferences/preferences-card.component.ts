import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { extractFieldErrors } from '../../../core/http/api-error';
import { ListViewMode, Preferences, UserSettingsService } from '../../../core/services/user-settings.service';
import { SettingsService } from '../services/settings.service';
import { AppCurrency } from '../settings.models';
import { LIST_VIEW_OPTIONS, currencySymbol } from '../shared/settings-labels';
import { samePreferences } from '../shared/settings-rules';

@Component({
  selector: 'app-preferences-card',
  standalone: false,
  template: `
    <section class="card" aria-labelledby="pref-title">
      <h3 id="pref-title">Zadane vrijednosti</h3>
      <p class="lead">Ove postavke važe samo za vaš račun.</p>

      <form [formGroup]="form" (ngSubmit)="save()" novalidate>
        @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }
        @if (done()) { <div class="ok" role="status">Postavke su sačuvane.</div> }

        <div class="field">
          <label for="pref-currency">Zadana valuta</label>
          <select id="pref-currency" formControlName="currencyId" aria-describedby="pref-currency-hint"
                  [class.is-invalid]="currencyError()" [attr.aria-invalid]="currencyError() ? true : null">
            <option [ngValue]="null">Osnovna valuta ({{ baseSymbol() }})</option>
            @for (c of currencies(); track c.id) { <option [ngValue]="c.id">{{ c.code }}{{ c.name ? ' – ' + c.name : '' }}</option> }
          </select>
          <small class="hint" id="pref-currency-hint">
            Unaprijed je izabrana pri objavi oglasa, u formi cijene oglasa i u filteru cijene na pregledu oglasa.
            Ugovori i uplate uvijek koriste valutu svog oglasa.
          </small>
          @if (currencyError(); as e) { <small class="error" role="alert">{{ e }}</small> }
        </div>

        <fieldset class="field radios">
          <legend>Zadani prikaz lista</legend>
          @for (o of viewOptions; track o.value) {
            <label class="radio">
              <input type="radio" formControlName="listView" [value]="o.value" />
              <span><b>{{ o.label }}</b><small>{{ o.hint }}</small></span>
            </label>
          }
          <small class="hint">Primjenjuje se na ekrane „Nekretnine“ i „Pregledaj nekretnine“. Na samom ekranu prikaz možete promijeniti u bilo kom trenutku.</small>
        </fieldset>

        <div class="actions">
          @if (changed()) { <small class="hint" role="status">Imate nesačuvane izmjene.</small> }
          <button type="button" class="btn btn--light" (click)="reset()" [disabled]="!changed() || saving()">Poništi izmjene</button>
          <button type="submit" class="btn" [disabled]="!changed() || saving()">{{ saving() ? 'Čuvanje...' : 'Sačuvaj postavke' }}</button>
        </div>
      </form>
    </section>
  `,
  styleUrl: '../shared/settings-cards.css',
})
export class PreferencesCardComponent implements OnInit {
  private readonly api = inject(SettingsService);
  private readonly userSettings = inject(UserSettingsService);
  private readonly destroyRef = inject(DestroyRef);

  readonly preferences = input.required<Preferences>();
  readonly currencies = input.required<AppCurrency[]>();
  readonly baseCurrencyCode = input.required<string>();

  readonly saved = output<Preferences>();

  readonly viewOptions = LIST_VIEW_OPTIONS;
  readonly form = new FormGroup({
    currencyId: new FormControl<number | null>(null),
    listView: new FormControl<ListViewMode>('Cards', { nonNullable: true }),
  });

  private readonly baseline = signal<Preferences>({ preferredCurrencyId: null, listView: 'Cards' });
  private readonly value = signal<Preferences>({ preferredCurrencyId: null, listView: 'Cards' });

  readonly changed = computed(() => !samePreferences(this.value(), this.baseline()));
  readonly baseSymbol = computed(() => currencySymbol(this.baseCurrencyCode()));

  readonly saving = signal(false);
  readonly done = signal(false);
  readonly error = signal<string | null>(null);
  private doneTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => {
      this.value.set(this.current());
      this.done.set(false);
    });
    this.destroyRef.onDestroy(() => clearTimeout(this.doneTimer));
  }

  ngOnInit(): void {
    this.baseline.set(this.preferences());
    this.reset();
  }

  private current(): Preferences {
    const v = this.form.getRawValue();
    return { preferredCurrencyId: v.currencyId, listView: v.listView };
  }

  reset(): void {
    const p = this.baseline();
    this.form.reset({ currencyId: p.preferredCurrencyId, listView: p.listView });
    this.error.set(null);
  }

  currencyError(): string | null {
    return this.form.controls.currencyId.errors?.['server'] ?? null;
  }

  save(): void {
    if (this.saving() || !this.changed()) return;

    this.error.set(null);
    this.done.set(false);
    this.saving.set(true);

    this.api.updatePreferences(this.current()).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.baseline.set(saved);
        this.userSettings.apply(saved); // the screens use the new values at once
        this.saved.emit(saved);

        this.done.set(true);
        clearTimeout(this.doneTimer);
        this.doneTimer = setTimeout(() => this.done.set(false), 4000);
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        this.handleError(err);
      },
    });
  }

  private handleError(err: HttpErrorResponse): void {
    const fields = extractFieldErrors(err);

    const currency = fields['preferredCurrencyId']?.[0];
    if (currency) {
      this.form.controls.currencyId.setErrors({ server: currency });
      this.form.controls.currencyId.markAsTouched();
    }

    const rest = Object.entries(fields)
      .filter(([key]) => key !== 'preferredCurrencyId')
      .flatMap(([, messages]) => messages);

    if (rest.length) this.error.set(rest.join(' '));
    else if (!currency) this.error.set(this.messageFor(err));
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    const fromServer = err.error?.detail ?? err.error?.message ?? err.error?.title;
    if (err.status === 409) return fromServer ?? 'Postavke se upravo čuvaju. Pokušajte ponovo.';
    return fromServer ?? 'Čuvanje nije uspjelo. Pokušajte ponovo.';
  }
}