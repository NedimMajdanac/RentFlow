import { LedgerDirection, LedgerKind, LedgerStatus } from '../ledger.models';

export const KIND_LABELS: Record<LedgerKind, string> = { Payment: 'Uplata', Refund: 'Povrat' };

export const STATUS_LABELS: Record<LedgerStatus, string> = {
  Pending: 'Na čekanju',
  Completed: 'Završeno',
  Failed: 'Odbijeno',
};

export const DIRECTION_LABELS: Record<LedgerDirection, string> = { None: '', Incoming: 'Dolazno', Outgoing: 'Odlazno' };

export const LEDGER_KIND_OPTIONS = [
  { value: 'Payment', label: 'Uplate' },
  { value: 'Refund', label: 'Povrati' },
] as const;

export const LEDGER_STATUS_OPTIONS = (Object.keys(STATUS_LABELS) as LedgerStatus[]).map((value) => ({
  value,
  label: STATUS_LABELS[value],
}));

export const LEDGER_DIRECTION_OPTIONS = [
  { value: 'Incoming', label: 'Dolazni novac' },
  { value: 'Outgoing', label: 'Odlazni novac' },
] as const;

export const LEDGER_CONTRACT_OPTIONS = [
  { value: 'Rent', label: 'Najam' },
  { value: 'Sale', label: 'Kupoprodaja' },
] as const;

export function statusHint(kind: LedgerKind, status: LedgerStatus): string {
  if (kind === 'Payment') {
    return status === 'Pending' ? 'Čeka potvrdu primaoca' : status === 'Completed' ? 'Novac je primljen' : 'Uplata je odbijena';
  }
  return status === 'Pending' ? 'Čeka potvrdu povrata' : status === 'Completed' ? 'Novac je vraćen' : 'Povrat je odbijen';
}