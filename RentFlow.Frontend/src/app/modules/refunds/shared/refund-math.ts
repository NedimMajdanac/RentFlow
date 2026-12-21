import { TransactionItem, TransactionPurpose } from '../../transactions/transaction.models';

const cents = (n: number) => Math.round(n * 100);

export type RefundState = 'none' | 'partial' | 'full';

type WithRefunds = Pick<TransactionItem, 'refunds'>;

export function refundedAmount(item: WithRefunds): number {
  return item.refunds.filter((r) => r.status === 'Completed').reduce((sum, r) => sum + cents(r.transactionAmount), 0) / 100;
}

export function pendingRefundAmount(item: WithRefunds): number {
  return item.refunds.filter((r) => r.status === 'Pending').reduce((sum, r) => sum + cents(r.transactionAmount), 0) / 100;
}

export function refundState(item: WithRefunds & Pick<TransactionItem, 'paidAmount'>): RefundState {
  const refunded = cents(refundedAmount(item));
  if (refunded <= 0) return 'none';
  return refunded >= cents(item.paidAmount) ? 'full' : 'partial';
}

export function refundedOnContract(items: readonly WithRefunds[]): number {
  return (
    items.reduce(
      (sum, item) =>
        sum + item.refunds.filter((r) => r.status === 'Completed').reduce((s, r) => s + cents(r.contractAmount), 0),
      0,
    ) / 100
  );
}

export function effectHint(purpose: TransactionPurpose): string {
  switch (purpose) {
    case 'Rent':
      return 'Potvrđen povrat ponovo otvara ratu: ako više nije pokrivena, postaje neplaćena.';
    case 'Deposit':
      return 'Vraćeni dio depozita može se ponovo uplatiti.';
    case 'Sale':
      return 'Potvrđen povrat umanjuje uplaćeno: prodaja se može završiti tek kad je cijena ponovo pokrivena.';
    default:
      return '';
  }
}