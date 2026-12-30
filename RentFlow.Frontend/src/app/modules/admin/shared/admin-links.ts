export function parseContractId(raw: string | null): number | null {
  if (raw === null || !/^\d+$/.test(raw)) return null;

  const n = Number(raw);
  return Number.isSafeInteger(n) && n > 0 ? n : null;
}

export function focusLabel(documentNumber: string | undefined, contractId: number): string {
  return documentNumber ?? `#${contractId}`;
}