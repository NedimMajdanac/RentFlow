import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { ListingKind } from '../../properties/property.models';
import { plural } from '../../../core/utils/date-utils';
import { AdminAgreement } from '../admin.models';

export function relatedText(paymentCount: number, refundCount: number): string {
  if (paymentCount === 0 && refundCount === 0) return 'Nema uplata';

  const parts: string[] = [];
  if (paymentCount > 0) parts.push(`${paymentCount} ${plural(paymentCount, 'uplata', 'uplate', 'uplata')}`);
  if (refundCount > 0) parts.push(`${refundCount} ${plural(refundCount, 'povrat', 'povrata', 'povrata')}`);
  return parts.join(' · ');
}

export function agreementDateLines(a: Pick<AdminAgreement, 'contractType' | 'startDate' | 'endDate' | 'completedOn'>): string[] {
  if (a.contractType === 'Rent') {
    return [a.endDate ? `${formatDateOnly(a.startDate)} – ${formatDateOnly(a.endDate)}` : formatDateOnly(a.startDate)];
  }

  const lines = [`Dogovor ${formatDateOnly(a.startDate)}`];
  if (a.completedOn) lines.push(`Transakcija ${formatDateOnly(a.completedOn)}`);
  return lines;
}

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