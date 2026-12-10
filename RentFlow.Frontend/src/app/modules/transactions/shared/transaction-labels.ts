import { InstallmentStatus, PaymentMethod, TransactionPurpose, TransactionStatus } from '../transaction.models';

export const PURPOSE_LABELS: Record<TransactionPurpose, string> = {
  Rent: 'Najamnina',
  Deposit: 'Depozit',
  Sale: 'Kupoprodajna cijena',
  Other: 'Ostalo',
};

export const METHOD_LABELS: Record<PaymentMethod, string> = {
  Cash: 'Gotovina',
  BankTransfer: 'Bankovni transfer',
  Other: 'Ostalo',
};

export const STATUS_LABELS: Record<TransactionStatus, string> = {
  Pending: 'Na čekanju',
  Completed: 'Potvrđena',
  Failed: 'Odbijena',
};

export const INSTALLMENT_LABELS: Record<InstallmentStatus, string> = {
  Unpaid: 'Neplaćena',
  Paid: 'Plaćena',
  Cancelled: 'Otkazana',
};

export const PURPOSE_OPTIONS = (Object.keys(PURPOSE_LABELS) as TransactionPurpose[]).map((value) => ({
  value,
  label: PURPOSE_LABELS[value],
}));

export const METHOD_OPTIONS = (Object.keys(METHOD_LABELS) as PaymentMethod[]).map((value) => ({
  value,
  label: METHOD_LABELS[value],
}));

export const STATUS_OPTIONS = (Object.keys(STATUS_LABELS) as TransactionStatus[]).map((value) => ({
  value,
  label: STATUS_LABELS[value],
}));