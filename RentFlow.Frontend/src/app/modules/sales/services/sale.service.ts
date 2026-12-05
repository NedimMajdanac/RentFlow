import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { ContractActionResult, ContractStatus } from '../../contracts/contract.models';
import { PagedResult } from '../../properties/property.models';
import {
  CompleteSaleResult,
  CreateSaleBody,
  SaleDetails,
  SaleListItem,
  SaleListQuery,
  SaleTermsBody,
} from '../sale.models';

@Injectable({ providedIn: 'root' })
export class SaleService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/sales`;
  private readonly contracts = `${environment.apiUrl}/api/contracts`;

  create(body: CreateSaleBody): Observable<{ id: number; status: ContractStatus }> {
    return this.http.post<{ id: number; status: ContractStatus }>(this.base, body);
  }

  update(id: number, body: SaleTermsBody): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, body);
  }

  complete(id: number, transactionDate: string): Observable<CompleteSaleResult> {
    return this.http.post<CompleteSaleResult>(`${this.base}/${id}/complete`, { transactionDate });
  }

  mine(q: SaleListQuery): Observable<PagedResult<SaleListItem>> {
      let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize).set('role', q.role);
      if (q.status) params = params.set('status', q.status);
      if (q.propertyId !== null) params = params.set('propertyId', q.propertyId);
      return this.http.get<PagedResult<SaleListItem>>(`${this.base}/my`, { params });
  }

  getById(id: number): Observable<SaleDetails> {
    return this.http.get<SaleDetails>(`${this.base}/${id}`);
  }

  activate(id: number): Observable<ContractActionResult> {
    return this.http.post<ContractActionResult>(`${this.contracts}/${id}/activate`, {});
  }

  terminate(id: number): Observable<ContractActionResult> {
    return this.http.post<ContractActionResult>(`${this.contracts}/${id}/terminate`, {});
  }
}