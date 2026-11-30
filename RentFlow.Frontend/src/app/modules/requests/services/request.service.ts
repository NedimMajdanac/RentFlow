import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import {
  CreateRequestBody,
  CreateRequestResult,
  DecisionResult,
  MyRequest,
  MyRequestsQuery,
  ReceivedQuery,
  ReceivedRequest,
  RequestDetails,
  RequestSummary,
} from '../request.models';

@Injectable({ providedIn: 'root' })
export class RequestService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/requests`;

  create(body: CreateRequestBody): Observable<CreateRequestResult> {
    return this.http.post<CreateRequestResult>(this.base, body);
  }

  mine(q: MyRequestsQuery): Observable<PagedResult<MyRequest>> {
    let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize);
    if (q.status) params = params.set('status', q.status);
    if (q.listingType) params = params.set('listingType', q.listingType);
    return this.http.get<PagedResult<MyRequest>>(`${this.base}/my`, { params });
  }

  received(q: ReceivedQuery): Observable<PagedResult<ReceivedRequest>> {
    let params = new HttpParams().set('pageNumber', q.pageNumber).set('pageSize', q.pageSize);
    if (q.status) params = params.set('status', q.status);
    if (q.propertyId !== null) params = params.set('propertyId', q.propertyId);
    return this.http.get<PagedResult<ReceivedRequest>>(`${this.base}/received`, { params });
  }

  summary(propertyId: number | null): Observable<RequestSummary> {
    let params = new HttpParams();
    if (propertyId !== null) params = params.set('propertyId', propertyId);
    return this.http.get<RequestSummary>(`${this.base}/received/summary`, { params });
  }

  getById(id: number): Observable<RequestDetails> {
    return this.http.get<RequestDetails>(`${this.base}/${id}`);
  }

  accept(id: number, note: string | null): Observable<DecisionResult> {
    return this.http.post<DecisionResult>(`${this.base}/${id}/accept`, { note });
  }

  reject(id: number, note: string | null): Observable<DecisionResult> {
    return this.http.post<DecisionResult>(`${this.base}/${id}/reject`, { note });
  }
}