import { RefundStatus } from '../refund.models';
import { RefundState } from './refund-math';

export const REFUND_STATUS_LABELS: Record<RefundStatus, string> = {
  Pending: 'Na čekanju',
  Completed: 'Vraćen',
  Failed: 'Odbijen',
};

export const REFUND_STATUS_HINTS: Record<RefundStatus, string> = {
  Pending: 'Čeka potvrdu da je novac vraćen',
  Completed: 'Novac je vraćen',
  Failed: 'Povrat je odbijen i ne računa se',
};

export const REFUND_STATUS_OPTIONS = (Object.keys(REFUND_STATUS_LABELS) as RefundStatus[]).map((value) => ({
  value,
  label: REFUND_STATUS_LABELS[value],
}));

export const REFUND_STATE_LABELS: Record<Exclude<RefundState, 'none'>, string> = {
  partial: 'Djelimično vraćeno',
  full: 'Vraćeno u cijelosti',
};