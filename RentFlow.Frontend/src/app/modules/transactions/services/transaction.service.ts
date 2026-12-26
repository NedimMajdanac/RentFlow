import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import {
  ChangeCurrencyBody,
  ChangeCurrencyResult,
  ContractPayments,
  CurrencyChangePreview,
  PaymentQuote,
  PaymentQuoteRequest,
  RecordTransactionBody,
  RecordTransactionResult,
  ResolveResult,
  TransactionItem,
  TransactionListQuery,
  TransactionSummary,
} from '../transaction.models';

export interface ReviewedPayment {
  paidAmount: number;
  paidCurrencyId: number;
}

@Injectable({ providedIn: 'root' })
export class TransactionService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/transactions`;

  record(body: RecordTransactionBody): Observable<RecordTransactionResult> {
    return this.http.post<RecordTransactionResult>(this.base, body);
  }

  quote(q: PaymentQuoteRequest): Observable<PaymentQuote> {
    const params = new HttpParams()
      .set('contractId', q.contractId)
      .set('amount', q.amount)
      .set('paidCurrencyId', q.paidCurrencyId)
      .set('paymentDate', q.paymentDate);
    return this.http.get<PaymentQuote>(`${this.base}/quote`, { params });
  }

  currencyPreview(id: number, paidCurrencyId: number): Observable<CurrencyChangePreview> {
    const params = new HttpParams().set('paidCurrencyId', paidCurrencyId);
    return this.http.get<CurrencyChangePreview>(`${this.base}/${id}/currency-preview`, { params });
  }

  changeCurrency(id: number, body: ChangeCurrencyBody): Observable<ChangeCurrencyResult> {
    return this.http.post<ChangeCurrencyResult>(`${this.base}/${id}/change-currency`, body);
  }

  confirm(id: number, note: string | null, reviewed?: ReviewedPayment): Observable<ResolveResult> {
    return this.http.post<ResolveResult>(`${this.base}/${id}/confirm`, {
      note,
      expectedPaidAmount: reviewed?.paidAmount ?? null,
      expectedPaidCurrencyId: reviewed?.paidCurrencyId ?? null,
    });
  }

  fail(id: number, note: string | null): Observable<ResolveResult> {
    return this.http.post<ResolveResult>(`${this.base}/${id}/fail`, { note });
  }

  forContract(contractId: number): Observable<ContractPayments> {
    return this.http.get<ContractPayments>(`${this.base}/contract/${contractId}`);
  }

  mine(q: TransactionListQuery): Observable<PagedResult<TransactionItem>> {
    let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize).set('role', q.role);
    if (q.status) params = params.set('status', q.status);
    if (q.purpose) params = params.set('purpose', q.purpose);
    if (q.from) params = params.set('from', q.from);
    if (q.to) params = params.set('to', q.to);
    return this.http.get<PagedResult<TransactionItem>>(`${this.base}/my`, { params });
  }

  summary(): Observable<TransactionSummary> {
    return this.http.get<TransactionSummary>(`${this.base}/my/summary`);
  }
}