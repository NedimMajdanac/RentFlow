import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import { AdminUser } from '../admin.models';

@Injectable({ providedIn: 'root' })
export class AdminUserService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/admin/users`;

  /** One page of the users of the application; the server refuses everybody who is not an admin. */
  list(pageNumber: number, pageSize: number): Observable<PagedResult<AdminUser>> {
    const params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    return this.http.get<PagedResult<AdminUser>>(this.base, { params });
  }
}