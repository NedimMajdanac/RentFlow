import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { ListingKind } from '../../properties/property.models';

export function priceText(price: number, currencyCode: string, kind: ListingKind): string {
  const money = formatMoney(price, currencyCode);
  return kind === 'Rent' ? `${money} / mj.` : money;
}

export function periodText(start: string | null, end: string | null): string {
  if (!start || !end) return '';
  return `${formatDateOnly(start)} – ${formatDateOnly(end)}`;
}

export function hasActions(...flags: boolean[]): boolean {
  return flags.some(Boolean);
}