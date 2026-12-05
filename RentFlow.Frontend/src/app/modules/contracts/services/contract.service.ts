import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import {
  ContractActionResult,
  ContractDetails,
  ContractListItem,
  ContractListQuery,
  ContractStatus,
  ContractSummary,
  ContractTermsBody,
  CreateContractBody,
} from '../contract.models';
import { ListingKind } from '../../properties/property.models';

@Injectable({ providedIn: 'root' })
export class ContractService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/contracts`;

  create(body: CreateContractBody): Observable<{ id: number; status: ContractStatus }> {
    return this.http.post<{ id: number; status: ContractStatus }>(this.base, body);
  }

  update(id: number, body: ContractTermsBody): Observable<void> {
    return this.http.put<void>(`${this.base}/${id}`, body);
  }

  mine(q: ContractListQuery): Observable<PagedResult<ContractListItem>> {
    let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize).set('role', q.role);
    if (q.status) params = params.set('status', q.status);
    if (q.type) params = params.set('type', q.type);
    if (q.propertyId !== null) params = params.set('propertyId', q.propertyId);
    return this.http.get<PagedResult<ContractListItem>>(`${this.base}/my`, { params });
  }

  summary(propertyId: number | null, type: ListingKind | null = null): Observable<ContractSummary> {
    let params = new HttpParams();
    if (propertyId !== null) params = params.set('propertyId', propertyId);
    if (type) params = params.set('type', type);
    return this.http.get<ContractSummary>(`${this.base}/my/summary`, { params });
  }

  getById(id: number): Observable<ContractDetails> {
    return this.http.get<ContractDetails>(`${this.base}/${id}`);
  }

  activate(id: number): Observable<ContractActionResult> {
    return this.http.post<ContractActionResult>(`${this.base}/${id}/activate`, {});
  }

  complete(id: number): Observable<ContractActionResult> {
    return this.http.post<ContractActionResult>(`${this.base}/${id}/complete`, {});
  }

  terminate(id: number): Observable<ContractActionResult> {
    return this.http.post<ContractActionResult>(`${this.base}/${id}/terminate`, {});
  }
}