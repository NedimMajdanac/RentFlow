import { LedgerFilters, LedgerQuery, LedgerScope } from '../ledger.models';

export const LEDGER_WINDOW = 2000;

export function countActiveFilters(f: LedgerFilters): number {
  const text = [f.kind, f.status, f.purpose, f.direction, f.contractType, f.from, f.to].filter((v) => v !== '').length;
  const ids = [f.currencyId, f.transactionId, f.contractId].filter((v) => v !== null).length;
  return text + ids;
}

export function rangeError(from: string, to: string): string | null {
  return from && to && to < from ? 'Krajnji datum ne može biti prije početnog.' : null;
}

export function maxPage(pageSize: number): number {
  return Math.max(1, Math.floor(LEDGER_WINDOW / pageSize));
}

export function visiblePages(totalCount: number, pageSize: number): number {
  return Math.min(Math.max(1, Math.ceil(totalCount / pageSize)), maxPage(pageSize));
}

export function exceedsWindow(totalCount: number): boolean {
  return totalCount > LEDGER_WINDOW;
}

type QueryLike = LedgerFilters & Partial<Pick<LedgerQuery, 'order' | 'pageNumber' | 'pageSize'>>;

export function toQueryParams(q: QueryLike, withPaging: boolean, scope: LedgerScope): Record<string, string> {
  const out: Record<string, string> = {};
  const set = (key: string, value: string | number | null | undefined) => {
    if (value !== null && value !== undefined && value !== '') out[key] = String(value);
  };

  set('kind', q.kind);
  set('status', q.status);
  set('purpose', q.purpose);
  if (scope === 'mine') set('direction', q.direction);
  set('contractType', q.contractType);
  set('currencyId', q.currencyId);
  set('transactionId', q.transactionId);
  set('contractId', q.contractId);
  set('from', q.from);
  set('to', q.to);

  if (withPaging) {
    set('order', q.order);
    set('pageNumber', q.pageNumber);
    set('pageSize', q.pageSize);
  }
  return out;
}