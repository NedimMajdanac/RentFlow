import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import { RequestStatus } from '../../requests/request.models';
import { AdminRequest, AdminRequestActionResult } from '../admin.models';

@Injectable({ providedIn: 'root' })
export class AdminRequestService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/admin/requests`;

  list(status: RequestStatus | '', pageNumber: number, pageSize: number): Observable<PagedResult<AdminRequest>> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<AdminRequest>>(this.base, { params });
  }

  reject(id: number, note: string | null): Observable<AdminRequestActionResult> {
    return this.http.post<AdminRequestActionResult>(`${this.base}/${id}/reject`, { note });
  }

  cancel(id: number): Observable<AdminRequestActionResult> {
    return this.http.post<AdminRequestActionResult>(`${this.base}/${id}/cancel`, {});
  }
}