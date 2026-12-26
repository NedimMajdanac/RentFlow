import { Currency } from '../../../core/services/currency.service';
import { formatMoney, formatRate } from '../../../core/utils/money';
import { CurrencyChange, PaymentQuote } from '../transaction.models';

export function pickInitialCurrency(list: readonly Pick<Currency, 'id'>[], currentId: number): number | null {
  return list.find((c) => c.id !== currentId)?.id ?? null;
}


export function reviewedPaidAmount(
  sameCurrency: boolean,
  amount: number,
  quote: Pick<PaymentQuote, 'paidAmount'> | null,
): number | null {
  if (sameCurrency) return amount;
  return quote ? quote.paidAmount : null;
}

export function rateLine(contractCurrencyCode: string, paidCurrencyCode: string, rate: number): string {
  return contractCurrencyCode === paidCurrencyCode
    ? 'bez preračuna'
    : `1 ${contractCurrencyCode} = ${formatRate(rate)} ${paidCurrencyCode}`;
}

export function changeLine(c: CurrencyChange, contractCurrencyCode: string): string {
  const base = `${formatMoney(c.previousPaidAmount, c.previousCurrencyCode)} → ${formatMoney(c.newPaidAmount, c.newCurrencyCode)}`;
  return c.newCurrencyCode === contractCurrencyCode
    ? base
    : `${base} (${rateLine(contractCurrencyCode, c.newCurrencyCode, c.newAppliedRate)})`;
}