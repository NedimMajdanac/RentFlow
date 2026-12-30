import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { ListingStatus } from '../../listings/listing.models';
import { PagedResult } from '../../properties/property.models';
import { AdminListing, AdminListingActionResult } from '../admin.models';
import { imageOverlay } from 'leaflet';

@Injectable({ providedIn: 'root' })
export class AdminListingService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/admin/listings`;

  list(status: ListingStatus | '', pageNumber: number, pageSize: number): Observable<PagedResult<AdminListing>> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    if (status) params = params.set('status', status);
    return this.http.get<PagedResult<AdminListing>>(this.base, { params });
  }

  unpublish(id: number): Observable<AdminListingActionResult> {
    return this.http.post<AdminListingActionResult>(`${this.base}/${id}/unpublish`, {});
  }

  close(id: number): Observable<AdminListingActionResult> {
    return this.http.post<AdminListingActionResult>(`${this.base}/${id}/close`, {});
  }
}