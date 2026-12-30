import { AbstractControl, FormControl, FormGroup, ValidationErrors, ValidatorFn } from '@angular/forms';
import { rangeError } from '../../ledger/shared/ledger-filters';

export const periodValidator: ValidatorFn = (group: AbstractControl): ValidationErrors | null =>
  rangeError(group.get('from')?.value as string, group.get('to')?.value as string) ? { range: true } : null;

export function createPeriodForm() {
  return new FormGroup(
    {
      from: new FormControl('', { nonNullable: true }),
      to: new FormControl('', { nonNullable: true }),
    },
    { validators: [periodValidator] },
  );
}

export function isPeriodSet(value: { from?: string | null; to?: string | null }): boolean {
  return !!(value.from || value.to);
}