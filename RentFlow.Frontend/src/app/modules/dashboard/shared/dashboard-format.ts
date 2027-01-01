import { daysBetween, formatDateOnly, plural } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { ListingKind } from '../../properties/property.models';
import {
  DashboardAgreement,
  DashboardData,
  DashboardMoney,
  DashboardNextDue,
  DashboardOverdue,
  DashboardRequest,
  ListingStatusCounts,
  PropertyStatusCounts,
} from '../dashboard.models';

export function greeting(firstName: string, hour: number): string {
  const part = hour >= 5 && hour < 12 ? 'Dobro jutro' : hour >= 12 && hour < 18 ? 'Dobar dan' : 'Dobro veče';
  return firstName ? `${part}, ${firstName}` : part;
}

export function moneyLines(list: readonly DashboardMoney[]): string[] {
  return list.map((m) => formatMoney(m.amount, m.currencyCode));
}

export function overdueText(o: DashboardOverdue): string {
  if (o.count === 0) return 'Nema kašnjenja';
  return `${o.count} ${plural(o.count, 'rata', 'rate', 'rata')} · ${moneyLines(o.amounts).join(' · ')}`;
}

export function propertyBreakdown(p: PropertyStatusCounts): string {
  const parts: [number, string][] = [
    [p.free, 'slobodno'], [p.draft, 'nacrt'], [p.active, 'objavljeno'],
    [p.reserved, 'rezervisano'], [p.rented, 'iznajmljeno'], [p.sold, 'prodano'],
  ];
  return parts.filter(([n]) => n > 0).map(([n, label]) => `${n} ${label}`).join(' · ');
}

export function listingBreakdown(l: ListingStatusCounts): string {
  const parts: [number, string][] = [
    [l.draft, 'nacrt'], [l.reserved, 'rezervisano'], [l.rented, 'iznajmljeno'], [l.sold, 'prodano'], [l.closed, 'zatvoreno'],
  ];
  return parts.filter(([n]) => n > 0).map(([n, label]) => `${n} ${label}`).join(' · ');
}

export function agreementHint(draft: number, endingSoon: number): string {
  const parts: string[] = [];
  if (draft > 0) parts.push(`${draft} u pripremi`);
  if (endingSoon > 0) parts.push(`${endingSoon} ${endingSoon === 1 ? 'ističe' : 'ističu'} uskoro`);
  return parts.join(' · ');
}

export function endsText(a: Pick<DashboardAgreement, 'contractType' | 'endDate'>, today: string): string | null {
  if (a.contractType !== 'Rent' || !a.endDate) return null;

  const days = daysBetween(today, a.endDate);
  if (days < 0) return null;
  if (days === 0) return 'Ističe danas';
  if (days === 1) return 'Ističe sutra';
  return `Ističe za ${days} ${plural(days, 'dan', 'dana', 'dana')}`;
}

export function requestPeriod(r: Pick<DashboardRequest, 'desiredStartDate' | 'desiredEndDate'>): string {
  return r.desiredStartDate && r.desiredEndDate
    ? `${formatDateOnly(r.desiredStartDate)} – ${formatDateOnly(r.desiredEndDate)}`
    : '';
}

export function requestKindLabel(kind: ListingKind): string {
  return kind === 'Rent' ? 'Najam' : 'Kupovina';
}

export function agreementKindLabel(kind: ListingKind): string {
  return kind === 'Rent' ? 'Najam' : 'Prodaja';
}

export function otherPartyLabel(kind: ListingKind, asOwner: boolean): string {
  if (asOwner) return kind === 'Rent' ? 'Najmoprimac' : 'Kupac';
  return kind === 'Rent' ? 'Zakupodavac' : 'Prodavac';
}

export function agreementLink(a: Pick<DashboardAgreement, 'contractType' | 'id'>): (string | number)[] {
  return a.contractType === 'Sale' ? ['/contracts/sales', a.id] : ['/contracts', a.id];
}

export function nextDueValue(n: DashboardNextDue | null): string {
  return n ? formatDateOnly(n.dueDate) : '—';
}

export function nextDueHint(n: DashboardNextDue | null): string {
  if (!n) return 'Nema rata za plaćanje';
  const base = `${formatMoney(n.remaining, n.currencyCode)} · ${n.propertyTitle}`;
  return n.isOverdue ? `Kasni: ${base}` : base;
}

export function isNewUser(d: Pick<DashboardData, 'isOwner' | 'isParticipant'>): boolean {
  return !d.isOwner && !d.isParticipant;
}

export function roleChips(d: Pick<DashboardData, 'isOwner' | 'isParticipant' | 'isAdmin'>): string[] {
  const chips: string[] = [];
  if (d.isOwner) chips.push('Vlasnik nekretnina');
  if (d.isParticipant) chips.push('Najmoprimac ili kupac');
  if (d.isAdmin) chips.push('Administrator');
  return chips;
}