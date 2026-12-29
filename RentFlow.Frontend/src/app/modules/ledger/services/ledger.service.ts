import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { PagedResult } from '../../properties/property.models';
import { LedgerEntry, LedgerFilters, LedgerQuery, LedgerScope, LedgerSummary } from '../ledger.models';
import { toQueryParams } from '../shared/ledger-filters';

@Injectable({ providedIn: 'root' })
export class LedgerService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/ledger`;


  entries(q: LedgerQuery, scope: LedgerScope): Observable<PagedResult<LedgerEntry>> {
    const params = new HttpParams({ fromObject: toQueryParams(q, true, scope) });
    return this.http.get<PagedResult<LedgerEntry>>(scope === 'all' ? `${this.base}/all` : this.base, { params });
  }

  summary(f: LedgerFilters, scope: LedgerScope): Observable<LedgerSummary> {
    const params = new HttpParams({ fromObject: toQueryParams(f, false, scope) });
    return this.http.get<LedgerSummary>(scope === 'all' ? `${this.base}/all/summary` : `${this.base}/summary`, { params });
  }
}