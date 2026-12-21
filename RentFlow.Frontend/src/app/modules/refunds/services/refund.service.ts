import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import {
  RecordRefundBody,
  RecordRefundResult,
  RefundDetails,
  RefundItem,
  RefundListQuery,
  RefundQuote,
  RefundQuoteRequest,
  RefundSummary,
  ResolveRefundResult,
} from '../refund.models';

@Injectable({ providedIn: 'root' })
export class RefundService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/refunds`;

  record(body: RecordRefundBody): Observable<RecordRefundResult> {
    return this.http.post<RecordRefundResult>(this.base, body);
  }

  quote(q: RefundQuoteRequest): Observable<RefundQuote> {
    const params = new HttpParams()
      .set('transactionId', q.transactionId)
      .set('amount', q.amount)
      .set('refundCurrencyId', q.refundCurrencyId)
      .set('refundDate', q.refundDate);
    return this.http.get<RefundQuote>(`${this.base}/quote`, { params });
  }

  confirm(id: number, note: string | null): Observable<ResolveRefundResult> {
    return this.http.post<ResolveRefundResult>(`${this.base}/${id}/confirm`, { note });
  }

  fail(id: number, note: string | null): Observable<ResolveRefundResult> {
    return this.http.post<ResolveRefundResult>(`${this.base}/${id}/fail`, { note });
  }

  mine(q: RefundListQuery): Observable<PagedResult<RefundItem>> {
    let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize).set('role', q.role);
    if (q.status) params = params.set('status', q.status);
    if (q.from) params = params.set('from', q.from);
    if (q.to) params = params.set('to', q.to);
    return this.http.get<PagedResult<RefundItem>>(`${this.base}/my`, { params });
  }

  summary(): Observable<RefundSummary> {
    return this.http.get<RefundSummary>(`${this.base}/my/summary`);
  }

  getById(id: number): Observable<RefundDetails> {
    return this.http.get<RefundDetails>(`${this.base}/${id}`);
  }
}