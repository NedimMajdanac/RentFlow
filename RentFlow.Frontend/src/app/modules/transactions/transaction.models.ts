import { ListingKind } from '../properties/property.models';

export type TransactionPurpose = 'Rent' | 'Deposit' | 'Sale' | 'Other';
export type PaymentMethod = 'Cash' | 'BankTransfer' | 'Other';
export type TransactionStatus = 'Pending' | 'Completed' | 'Failed';
export type InstallmentStatus = 'Unpaid' | 'Paid' | 'Cancelled';
export type TransactionRole = 'Any' | 'Received' | 'Paid';

export interface TransactionRefund {
  id: number;
  amount: number;
  currencyCode: string;
  reason: string | null;
  createdAtUtc: string;
}

export interface TransactionItem {
  id: number;
  contractId: number;
  contractType: ListingKind;
  propertyTitle: string;
  payerName: string;
  receiverName: string;
  documentNumber: string;

  purpose: TransactionPurpose;
  method: PaymentMethod;
  status: TransactionStatus;
  paymentDate: string;

  originalAmount: number;
  originalCurrencyCode: string;
  paidAmount: number;
  paidCurrencyCode: string;
  appliedRate: number;

  installmentId: number | null;
  installmentDueDate: string | null;

  note: string | null;
  resolutionNote: string | null;
  recordedByName: string;
  resolvedByName: string | null;
  createdAtUtc: string;
  executedAtUtc: string | null;

  canResolve: boolean;
  paidCurrencyId: number;
  canChangeCurrency: boolean;
  currencyChanges: CurrencyChange[];
  refunds: TransactionRefund[];
    
  refundableAmount: number;
  canRefund: boolean;
}

export interface Installment {
  id: number;
  dueDate: string;
  amount: number;
  status: InstallmentStatus;
  paid: number;
  pending: number;
  remaining: number;
  isOverdue: boolean;
}

export interface PaymentSummary {
  agreed: number;
  paid: number;
  pending: number;
  remaining: number;
  overdueAmount: number;
  overdueCount: number;
  otherPaid: number;
}

export interface ContractPayments {
  contractId: number;
  contractType: ListingKind;
  contractStatus: 'Draft' | 'Active' | 'Completed' | 'Terminated';
  documentNumber: string;
  currencyCode: string;
  isReceiver: boolean;
  isPayer: boolean;
  allowedPurposes: TransactionPurpose[];
  summary: PaymentSummary;
  installments: Installment[];
  transactions: TransactionItem[];
}

export interface CurrencyTotal {
  currencyCode: string;
  amount: number;
}

export interface TransactionSummary {
  pendingToConfirm: number;
  pendingAnnounced: number;
  received: CurrencyTotal[];
  paid: CurrencyTotal[];
}

export interface PaymentQuote {
  originalAmount: number;
  originalCurrencyCode: string;
  paidAmount: number;
  paidCurrencyCode: string;
  appliedRate: number;
  sameCurrency: boolean;
  rateValidFromUtc: string | null;
  baseCurrencyCode: string;
  originalRateToBase: number;
  paidRateToBase: number;
  steps: string[];
}

export interface PaymentQuoteRequest {
  contractId: number;
  amount: number;
  paidCurrencyId: number;
  paymentDate: string;
}

export interface RecordTransactionBody {
  contractId: number;
  purpose: TransactionPurpose;
  installmentId: number | null;
  amount: number;
  paidCurrencyId: number | null;
  paymentDate: string;
  method: PaymentMethod;
  status: 'Completed' | 'Pending' | null;
  note: string | null;
  idempotencyKey: string;
  expectedPaidAmount: number | null;
}

export interface RecordTransactionResult {
  id: number;
  status: TransactionStatus;
  paidAmount: number;
  paidCurrencyCode: string;
  appliedRate: number;
  installmentStatus: InstallmentStatus | null;
  alreadyRecorded: boolean;
}

export interface ResolveResult {
  status: TransactionStatus;
  installmentStatus: InstallmentStatus | null;
  executedAtUtc: string | null;
}

export interface ResolveRequest {
  item: TransactionItem;
  action: 'confirm' | 'fail';
}

export interface TransactionListQuery {
  status: TransactionStatus | '';
  purpose: TransactionPurpose | '';
  role: TransactionRole;
  from: string;
  to: string;
  pageNumber: number;
  pageSize: number;
}

export type RefundStatus = 'Pending' | 'Completed' | 'Failed';

export interface TransactionRefund {
  id: number;
  status: RefundStatus;
  refundDate: string;
  amount: number;
  currencyCode: string;
  transactionAmount: number;
  contractAmount: number;
  reason: string | null;
  resolutionNote: string | null;
  createdAtUtc: string;
  canResolve: boolean;
}

export interface CurrencyChange {
  id: number;
  changedAtUtc: string;
  changedByName: string;
  previousCurrencyCode: string;
  previousPaidAmount: number;
  previousAppliedRate: number;
  newCurrencyCode: string;
  newPaidAmount: number;
  newAppliedRate: number;
  note: string | null;
}

export interface CurrentConversion {
  paidCurrencyId: number;
  paidCurrencyCode: string;
  paidAmount: number;
  appliedRate: number;
}

export interface CurrencyChangePreview {
  canChange: boolean;
  cannotChangeReason: string | null;
  current: CurrentConversion;
  isChange: boolean;
  proposed: PaymentQuote | null;
}

export interface ChangeCurrencyBody {
  paidCurrencyId: number;
  expectedPaidAmount: number;
  note: string | null;
}

export interface ChangeCurrencyResult {
  transactionId: number;
  previousCurrencyCode: string;
  previousPaidAmount: number;
  previousAppliedRate: number;
  currencyCode: string;
  paidAmount: number;
  appliedRate: number;
  changedAtUtc: string;
}