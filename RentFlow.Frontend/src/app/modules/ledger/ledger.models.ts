import { ListingKind } from '../properties/property.models';
import { TransactionPurpose } from '../transactions/transaction.models';

export type LedgerKind = 'Payment' | 'Refund';
export type LedgerStatus = 'Pending' | 'Completed' | 'Failed';
export type LedgerDirection = 'None' | 'Incoming' | 'Outgoing';
export type LedgerOrder = 'Newest' | 'Oldest';
export type LedgerScope = 'mine' | 'all';

export interface LedgerOriginal {
  transactionId: number;
  paymentDate: string;
  paidAmount: number;
  paidCurrencyCode: string;
  status: LedgerStatus;
}

export interface LedgerRefundTotals {
  count: number;
  refunded: number;
  pending: number;
}

export interface LedgerEntry {
  kind: LedgerKind;
  id: number;
  date: string;
  status: LedgerStatus;
  purpose: TransactionPurpose;
  direction: LedgerDirection;

  contractId: number;
  contractType: ListingKind;
  documentNumber: string;
  propertyTitle: string;
  payerName: string;
  receiverName: string;

  amount: number;
  currencyCode: string;
  sourceAmount: number;
  sourceCurrencyCode: string;
  appliedRate: number;
  converted: boolean;
  rateValidFromUtc: string | null;

  contractAmount: number;
  contractCurrencyCode: string;

  note: string | null;
  resolutionNote: string | null;
  createdAtUtc: string;
  executedAtUtc: string | null;

  original: LedgerOriginal | null;
  refunds: LedgerRefundTotals | null;
}

export interface LedgerCurrencyTotal {
  currencyCode: string;
  incoming: number;
  outgoing: number;
  net: number;
}

export interface LedgerSummary {
  paymentCount: number;
  refundCount: number;
  pendingCount: number;
  completedCount: number;
  failedCount: number;
  totals: LedgerCurrencyTotal[];
}

export interface LedgerFilters {
  kind: LedgerKind | '';
  status: LedgerStatus | '';
  purpose: TransactionPurpose | '';
  direction: 'Incoming' | 'Outgoing' | '';
  contractType: ListingKind | '';
  currencyId: number | null;
  transactionId: number | null;
  contractId: number | null;
  from: string;
  to: string;
}

export interface LedgerQuery extends LedgerFilters {
  order: LedgerOrder;
  pageNumber: number;
  pageSize: number;
}

export const EMPTY_FILTERS: LedgerFilters = {
  kind: '',
  status: '',
  purpose: '',
  direction: '',
  contractType: '',
  currencyId: null,
  transactionId: null,
  contractId: null,
  from: '',
  to: '',
};