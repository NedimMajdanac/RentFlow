import { formatDateOnly } from '../../../core/utils/date-utils';
import { formatMoney } from '../../../core/utils/money';
import { PURPOSE_LABELS } from '../../transactions/shared/transaction-labels';
import { RecordRefundResult, RefundDecisionRequest, RefundItem, ResolveRefundResult } from '../refund.models';

export function nestedRefundLines(d: RefundDecisionRequest): string[] {
  return [
    `${formatMoney(d.refund.amount, d.refund.currencyCode)} · ${PURPOSE_LABELS[d.item.purpose]}`,
    `${d.item.propertyTitle} · ${d.item.documentNumber}`,
    `Datum povrata: ${formatDateOnly(d.refund.refundDate)}${d.refund.reason ? ' · ' + d.refund.reason : ''}`,
  ];
}

export function listRefundLines(r: RefundItem): string[] {
  return [
    `${formatMoney(r.amount, r.currencyCode)} · ${PURPOSE_LABELS[r.purpose]}`,
    `${r.propertyTitle} · ${r.documentNumber}`,
    `Datum povrata: ${formatDateOnly(r.refundDate)}${r.reason ? ' · ' + r.reason : ''}`,
  ];
}

export function savedMessage(res: RecordRefundResult): string {
  if (res.alreadyRecorded) return 'Povrat je već bio evidentiran.';
  return res.status === 'Pending' ? 'Povrat je evidentiran i čeka potvrdu.' : 'Povrat je evidentiran.';
}

export function resolvedMessage(res: ResolveRefundResult): string {
  return res.status === 'Completed' ? 'Povrat je potvrđen.' : 'Povrat je odbijen.';
}