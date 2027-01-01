import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup } from '@angular/forms';
import { extractFieldErrors } from '../../../core/http/api-error';
import { SignOutService } from '../../../core/services/sign-out.service';
import { SettingsService } from '../services/settings.service';
import { PASSWORD_MAX, PASSWORD_MIN, passwordFormValidator, passwordMessages } from '../shared/settings-rules';

type Field = 'current' | 'next' | 'confirm';

const SERVER_FIELDS: Record<string, Field> = { currentPassword: 'current', newPassword: 'next', confirmPassword: 'confirm' };

@Component({
  selector: 'app-password-card',
  standalone: false,
  template: `
    <section class="card" aria-labelledby="pw-title">
      <h3 id="pw-title">Promjena lozinke</h3>
      <p class="lead">Nakon promjene bit ćete odjavljeni sa svih uređaja i prijavljujete se novom lozinkom.</p>

      <form [formGroup]="form" (ngSubmit)="submit()" novalidate>
        @if (error(); as e) { <div class="alert" role="alert">{{ e }}</div> }
        @if (done()) {
          <div class="ok" role="status">Lozinka je promijenjena. Za trenutak ćete biti odjavljeni, pa se prijavite novom lozinkom.</div>
        }

        <div class="field">
          <label for="pw-current">Trenutna lozinka</label>
          <input id="pw-current" [type]="show() ? 'text' : 'password'" formControlName="current" autocomplete="current-password"
                 [class.is-invalid]="fieldError('current')" [attr.aria-invalid]="fieldError('current') ? true : null" />
          @if (fieldError('current'); as e) { <small class="error" role="alert">{{ e }}</small> }
        </div>

        <div class="field">
          <label for="pw-new">Nova lozinka</label>
          <input id="pw-new" [type]="show() ? 'text' : 'password'" formControlName="next" autocomplete="new-password"
                 aria-describedby="pw-new-hint"
                 [class.is-invalid]="fieldError('next')" [attr.aria-invalid]="fieldError('next') ? true : null" />
          <small class="hint" id="pw-new-hint">Najmanje {{ min }} znakova, s bar jednim slovom i jednom cifrom.</small>
          @if (fieldError('next'); as e) { <small class="error" role="alert">{{ e }}</small> }
        </div>

        <div class="field">
          <label for="pw-confirm">Potvrda nove lozinke</label>
          <input id="pw-confirm" [type]="show() ? 'text' : 'password'" formControlName="confirm" autocomplete="new-password"
                 [class.is-invalid]="fieldError('confirm')" [attr.aria-invalid]="fieldError('confirm') ? true : null" />
          @if (fieldError('confirm'); as e) { <small class="error" role="alert">{{ e }}</small> }
        </div>

        <label class="check"><input type="checkbox" [checked]="show()" (change)="toggle($event)" /> Prikaži lozinke</label>

        <div class="actions">
          <button type="submit" class="btn" [disabled]="saving() || done()">{{ saving() ? 'Čuvanje...' : 'Promijeni lozinku' }}</button>
        </div>
      </form>
    </section>
  `,
  styleUrl: '../shared/settings-cards.css',
})
export class PasswordCardComponent {
  private readonly api = inject(SettingsService);
  private readonly signOut = inject(SignOutService);

  readonly min = PASSWORD_MIN;
  readonly max = PASSWORD_MAX;

  readonly form = new FormGroup(
    {
      current: new FormControl('', { nonNullable: true }),
      next: new FormControl('', { nonNullable: true }),
      confirm: new FormControl('', { nonNullable: true }),
    },
    { validators: [passwordFormValidator] },
  );

  private readonly value = signal({ current: '', next: '', confirm: '' });
  private readonly messages = computed(() => {
    const v = this.value();
    return passwordMessages(v.current, v.next, v.confirm);
  });

  readonly show = signal(false);
  readonly saving = signal(false);
  readonly done = signal(false);
  readonly error = signal<string | null>(null);
  private signOutTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    this.form.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.value.set(this.form.getRawValue()));
    inject(DestroyRef).onDestroy(() => clearTimeout(this.signOutTimer));
  }

  toggle(event: Event): void {
    this.show.set((event.target as HTMLInputElement).checked);
  }

  fieldError(name: Field): string | null {
    const control = this.form.controls[name];
    if (!(control.touched || control.dirty)) return null;
    return control.errors?.['server'] ?? this.messages()[name];
  }

  submit(): void {
    if (this.saving() || this.done()) return;
    this.error.set(null);

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const v = this.form.getRawValue();
    this.saving.set(true);

    this.api.changePassword({ currentPassword: v.current, newPassword: v.next, confirmPassword: v.confirm }).subscribe({
      next: () => {
        this.saving.set(false);
        this.done.set(true);
        this.form.reset({ current: '', next: '', confirm: '' });

        this.signOutTimer = setTimeout(() => this.signOut.signOut(), 2500);
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        this.handleError(err);
      },
    });
  }

  private handleError(err: HttpErrorResponse): void {
    const rest: string[] = [];
    let matched = false;

    for (const [key, messages] of Object.entries(extractFieldErrors(err))) {
      const control = SERVER_FIELDS[key] ? this.form.controls[SERVER_FIELDS[key]] : null;
      if (control) {
        control.setErrors({ server: messages[0] });
        control.markAsTouched();
        matched = true;
      } else {
        rest.push(...messages);
      }
    }

    if (rest.length) this.error.set(rest.join(' '));
    else if (!matched) this.error.set(this.messageFor(err));
  }

  private messageFor(err: HttpErrorResponse): string {
    if (err.status === 0) return 'Server nije dostupan. Provjerite vezu i pokušajte ponovo.';
    return err.error?.detail ?? err.error?.message ?? err.error?.title ?? 'Promjena lozinke nije uspjela. Pokušajte ponovo.';
  }
}