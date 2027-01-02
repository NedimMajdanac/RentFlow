import { ActivityFilters } from '../admin.models';

export const MIN_USER_SEARCH = 2;

export function countActiveFilters(f: ActivityFilters): number {
  return (f.userId !== null ? 1 : 0) + (f.type ? 1 : 0) + (f.from ? 1 : 0) + (f.to ? 1 : 0);
}


export function offsetMinutes(now: Pick<Date, 'getTimezoneOffset'> = new Date()): number {
  const minutes = -now.getTimezoneOffset();
  return Number.isFinite(minutes) ? Math.round(minutes) + 0 : 0; // + 0 turns -0 into 0
}

export function toActivityParams(
  f: ActivityFilters, offset: number, pageNumber: number, pageSize: number,
): Record<string, string> {
  const out: Record<string, string> = {};

  if (f.userId !== null) out['userId'] = String(f.userId);
  if (f.type) out['type'] = f.type;
  if (f.from) out['from'] = f.from;
  if (f.to) out['to'] = f.to;
  if (f.from || f.to) out['offsetMinutes'] = String(offset);

  out['pageNumber'] = String(pageNumber);
  out['pageSize'] = String(pageSize);
  return out;
}

export type SearchState = 'idle' | 'short' | 'ok';

export function searchState(term: string): SearchState {
  const t = term.trim();
  if (!t) return 'idle';
  return t.length < MIN_USER_SEARCH ? 'short' : 'ok';
}

export function moveActive(current: number, delta: 1 | -1, count: number): number {
  if (count <= 0) return -1;
  if (current < 0) return delta > 0 ? 0 : count - 1;
  return (((current + delta) % count) + count) % count;
}