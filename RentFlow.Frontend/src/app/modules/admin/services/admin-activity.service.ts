import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import { ActivityFilters, ActivityItem, ActivityTypeOption, ActivityUser } from '../admin.models';
import { offsetMinutes, toActivityParams } from '../shared/activity-filters';

@Injectable({ providedIn: 'root' })
export class AdminActivityService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/admin/activity`;

  list(f: ActivityFilters, pageNumber: number, pageSize: number): Observable<PagedResult<ActivityItem>> {
    const params = new HttpParams({ fromObject: toActivityParams(f, offsetMinutes(), pageNumber, pageSize) });
    return this.http.get<PagedResult<ActivityItem>>(this.base, { params });
  }

  types(): Observable<ActivityTypeOption[]> {
    return this.http.get<ActivityTypeOption[]>(`${this.base}/types`);
  }

  searchUsers(search: string): Observable<ActivityUser[]> {
    return this.http.get<ActivityUser[]>(`${this.base}/users`, { params: new HttpParams().set('search', search) });
  }
}