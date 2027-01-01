import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { Preferences } from '../../../core/services/user-settings.service';

export const PASSWORD_MIN = 8;
export const PASSWORD_MAX = 128;

export interface PasswordMessages {
  current: string | null;
  next: string | null;
  confirm: string | null;
}

export function passwordMessages(current: string, next: string, confirm: string): PasswordMessages {
  let nextMessage: string | null = null;
  if (!next) nextMessage = 'Unesite novu lozinku.';
  else if (next.length < PASSWORD_MIN) nextMessage = `Lozinka mora imati najmanje ${PASSWORD_MIN} znakova.`;
  else if (next.length > PASSWORD_MAX) nextMessage = `Lozinka može imati najviše ${PASSWORD_MAX} znakova.`;
  else if (!/\p{L}/u.test(next)) nextMessage = 'Lozinka mora sadržavati slovo.';
  else if (!/\p{Nd}/u.test(next)) nextMessage = 'Lozinka mora sadržavati cifru.';
  else if (current && next === current) nextMessage = 'Nova lozinka mora biti različita od trenutne.';

  return {
    current: current ? null : 'Unesite trenutnu lozinku.',
    next: nextMessage,
    confirm: !confirm ? 'Potvrdite novu lozinku.' : confirm !== next ? 'Lozinke se ne podudaraju.' : null,
  };
}

export function hasPasswordProblems(m: PasswordMessages): boolean {
  return !!(m.current || m.next || m.confirm);
}

export const passwordFormValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const value = (name: string) => String(group.get(name)?.value ?? '');
  return hasPasswordProblems(passwordMessages(value('current'), value('next'), value('confirm'))) ? { password: true } : null;
};

export function samePreferences(a: Preferences, b: Preferences): boolean {
  return a.preferredCurrencyId === b.preferredCurrencyId && a.listView === b.listView;
}