const CURRENCY_LABELS: Record<string, string> = { BAM: 'KM', EUR: 'EUR' };

export function formatMoney(amount: number, currencyCode: string): string {
  const text = amount.toLocaleString('bs-BA', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  return `${text} ${CURRENCY_LABELS[currencyCode] ?? currencyCode}`;
}

export function formatRate(rate: number): string {
  return rate.toLocaleString('bs-BA', { minimumFractionDigits: 2, maximumFractionDigits: 6 });
}