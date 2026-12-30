import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';
import { ContractStatus } from '../../contracts/contract.models';
import { PagedResult } from '../../properties/property.models';
import { AdminAgreement } from '../admin.models';

export interface AgreementFilters {
  status: ContractStatus | '';
  from: string;
  to: string;
  contractId: number | null;
}

@Injectable({ providedIn: 'root' })
export class AdminAgreementService {
  private readonly http = inject(HttpClient);
  private readonly base = `${environment.apiUrl}/api/admin/agreements`;

  list(f: AgreementFilters, pageNumber: number, pageSize: number): Observable<PagedResult<AdminAgreement>> {
    let params = new HttpParams().set('pageNumber', pageNumber).set('pageSize', pageSize);
    if (f.status) params = params.set('status', f.status);
    if (f.from) params = params.set('from', f.from);
    if (f.to) params = params.set('to', f.to);
    if (f.contractId !== null) params = params.set('contractId', f.contractId);
    return this.http.get<PagedResult<AdminAgreement>>(this.base, { params });
  }
}