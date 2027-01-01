import { formatRate } from '../../../core/utils/money';
import { ListViewMode } from '../../../core/services/user-settings.service';
import { AppCurrency } from '../settings.models';

export const LIST_VIEW_OPTIONS: { value: ListViewMode; label: string; hint: string }[] = [
  { value: 'Cards', label: 'Kartice', hint: 'Nekretnine i oglasi se prikazuju kao kartice sa slikom.' },
  { value: 'List', label: 'Lista', hint: 'Nekretnine i oglasi se prikazuju kao kompaktna lista.' },
];

const SYMBOLS: Record<string, string> = { BAM: 'KM' };

export function currencySymbol(code: string): string {
  return SYMBOLS[code] ?? code;
}

export function roleLabel(isAdmin: boolean): string {
  return isAdmin ? 'Administrator' : 'Korisnik';
}

export function verifiedText(isVerified: boolean): string {
  return isVerified
    ? 'Profil je verifikovan.'
    : 'Profil nije verifikovan. Verifikacija se dobija kad u profilu unesete telefon, grad i adresu.';
}

export function rateText(c: AppCurrency, baseCode: string): string {
  if (c.isBase) return 'Osnovna valuta';
  if (c.rateToBase === null) return 'Nema kursa za danas';
  return `1 ${currencySymbol(c.code)} = ${formatRate(c.rateToBase)} ${currencySymbol(baseCode)}`;
}