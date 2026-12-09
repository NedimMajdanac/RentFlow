import { ContractPayments, TransactionItem, TransactionPurpose } from '../transaction.models';

const cents = (n: number) => Math.round(n * 100);

export function depositRemaining(deposit: number | null, transactions: readonly TransactionItem[]): number {
  if (!deposit || deposit <= 0) return 0;

  const used = transactions
    .filter((t) => t.purpose === 'Deposit' && t.status !== 'Failed')
    .reduce((sum, t) => sum + cents(t.originalAmount), 0);

  return Math.max(0, (cents(deposit) - used) / 100);
}


export function remainingFor(
  purpose: TransactionPurpose | '',
  payments: ContractPayments,
  installmentId: number | null,
  deposit: number | null,
): number | null {
  switch (purpose) {
    case 'Rent':
      return payments.installments.find((i) => i.id === installmentId)?.remaining ?? null;
    case 'Deposit':
      return depositRemaining(deposit, payments.transactions);
    case 'Sale':
      return payments.summary.remaining;
    default:
      return null;
  }
}

export function exceedsLimit(amount: number, limit: number | null): boolean {
  return limit !== null && cents(amount) > cents(limit);
}


export function availablePurposes(payments: ContractPayments, deposit: number | null): TransactionPurpose[] {
  return payments.allowedPurposes.filter((purpose) => {
    if (purpose === 'Deposit') return depositRemaining(deposit, payments.transactions) > 0;
    if (purpose === 'Sale') return payments.summary.remaining > 0;
    return true;
  });
}