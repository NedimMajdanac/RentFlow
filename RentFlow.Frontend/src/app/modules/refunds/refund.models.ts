import { ListingKind } from '../properties/property.models';
import {
  CurrencyTotal,
  InstallmentStatus,
  RefundStatus,
  TransactionItem,
  TransactionPurpose,
  TransactionRefund,
} from '../transactions/transaction.models';

export type { RefundStatus };
export type RefundRole = 'Any' | 'Issued' | 'Received';

export interface RefundConversion {
  baseCurrencyCode: string;
  sourceRateToBase: number;
  refundRateToBase: number;
  rateValidFromUtc: string | null;
  exchangeRateId: number | null;
  ruleVersion: number;
}

export interface RefundItem {
  id: number;
  transactionId: number;
  contractId: number;
  contractType: ListingKind;
  propertyTitle: string;
  payerName: string;
  receiverName: string;
  documentNumber: string;
  purpose: TransactionPurpose;

  status: RefundStatus;
  refundDate: string;

  amount: number;
  currencyCode: string;
  transactionAmount: number;
  paymentCurrencyCode: string;
  paymentAmount: number;
  contractAmount: number;
  contractCurrencyCode: string;
  appliedRate: number;
  conversion: RefundConversion;

  reason: string | null;
  resolutionNote: string | null;
  createdByName: string;
  resolvedByName: string | null;
  createdAtUtc: string;
  executedAtUtc: string | null;
  canResolve: boolean;
}

export interface RefundDetails {
  refund: RefundItem;
  formula: string;
  steps: string[];
  verified: boolean;
  problems: string[];
}

export interface RefundSummary {
  total: number;
  pending: number;
  completed: number;
  failed: number;
  issued: CurrencyTotal[];
  received: CurrencyTotal[];
}

export interface RefundQuoteRequest {
  transactionId: number;
  amount: number;
  refundCurrencyId: number;
  refundDate: string;
}

export interface RefundQuote {
  amount: number;
  paymentCurrencyCode: string;
  refundAmount: number;
  refundCurrencyCode: string;
  appliedRate: number;
  sameCurrency: boolean;
  rateValidFromUtc: string | null;
  baseCurrencyCode: string;
  steps: string[];
}

export interface RecordRefundBody {
  transactionId: number;
  amount: number;
  refundCurrencyId: number | null;
  refundDate: string;
  reason: string;
  status: 'Completed' | 'Pending';
  idempotencyKey: string;
}

export interface RecordRefundResult {
  id: number;
  status: RefundStatus;
  amount: number;
  currencyCode: string;
  appliedRate: number;
  remainingRefundable: number;
  paymentCurrencyCode: string;
  installmentStatus: InstallmentStatus | null;
  alreadyRecorded: boolean;
}

export interface ResolveRefundResult {
  status: RefundStatus;
  installmentStatus: InstallmentStatus | null;
  executedAtUtc: string | null;
}

export interface RefundListQuery {
  status: RefundStatus | '';
  role: RefundRole;
  from: string;
  to: string;
  pageNumber: number;
  pageSize: number;
}

export interface RefundDecisionRequest {
  item: TransactionItem;
  refund: TransactionRefund;
  action: 'confirm' | 'fail';
}

export interface RefundListDecision {
  item: RefundItem;
  action: 'confirm' | 'fail';
}