import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { LedgerCurrencyTotal, LedgerEntry } from '../ledger.models';

const MINUS = '\u2212';

export function directionSign(direction: LedgerEntry['direction']): string {
  return direction === 'Incoming' ? '+' : direction === 'Outgoing' ? MINUS : '';
}

export function signedAmount(e: Pick<LedgerEntry, 'direction' | 'amount' | 'currencyCode'>): string {
  return `${directionSign(e.direction)}${formatMoney(e.amount, e.currencyCode)}`;
}

export function conversionLine(e: LedgerEntry): string | null {
  if (!e.converted) return null;
  return (
    `${formatMoney(e.sourceAmount, e.sourceCurrencyCode)} → ${formatMoney(e.amount, e.currencyCode)} ` +
    `(1 ${e.sourceCurrencyCode} = ${formatRate(e.appliedRate)} ${e.currencyCode})`
  );
}

export function refundedLine(e: LedgerEntry): string | null {
  if (e.kind !== 'Payment' || !e.refunds || e.refunds.count === 0) return null;

  const base = `Vraćeno ${formatMoney(e.refunds.refunded, e.currencyCode)} od ${formatMoney(e.amount, e.currencyCode)}`;
  return e.refunds.pending > 0 ? `${base}, na čekanju ${formatMoney(e.refunds.pending, e.currencyCode)}` : base;
}

export function originalLine(e: LedgerEntry): string | null {
  const o = e.original;
  if (e.kind !== 'Refund' || !o) return null;
  return `Uplata od ${formatDateOnly(o.paymentDate)} · ${formatMoney(o.paidAmount, o.paidCurrencyCode)}`;
}

export function contractLink(e: Pick<LedgerEntry, 'contractType' | 'contractId'>): (string | number)[] {
  return e.contractType === 'Sale' ? ['/contracts/sales', e.contractId] : ['/contracts', e.contractId];
}

export function peopleLine(e: Pick<LedgerEntry, 'kind' | 'payerName' | 'receiverName'>): string {
  return e.kind === 'Payment' ? `${e.payerName} → ${e.receiverName}` : `${e.receiverName} → ${e.payerName}`;
}

export function entryTrack(e: Pick<LedgerEntry, 'kind' | 'id'>): string {
  return `${e.kind}-${e.id}`;
}

export function incomingLines(totals: readonly LedgerCurrencyTotal[]): string[] {
  return totals.filter((t) => t.incoming > 0).map((t) => formatMoney(t.incoming, t.currencyCode));
}

export function outgoingLines(totals: readonly LedgerCurrencyTotal[]): string[] {
  return totals.filter((t) => t.outgoing > 0).map((t) => formatMoney(t.outgoing, t.currencyCode));
}

export function netLines(totals: readonly LedgerCurrencyTotal[]): string[] {
  return totals
    .filter((t) => t.incoming > 0 || t.outgoing > 0)
    .map((t) => `${t.net < 0 ? MINUS : '+'}${formatMoney(Math.abs(t.net), t.currencyCode)}`);
}