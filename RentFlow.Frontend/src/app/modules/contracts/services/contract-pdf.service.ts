import { HttpClient, HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment.development';

export type DocumentKind = 'rent' | 'sale';

@Injectable({ providedIn: 'root' })
export class ContractPdfService {
  private readonly http = inject(HttpClient);

  fetch(kind: DocumentKind, id: number): Observable<HttpResponse<Blob>> {
    const path = kind === 'sale' ? 'sales' : 'contracts';
    return this.http.get(`${environment.apiUrl}/api/${path}/${id}/pdf`, {
      responseType: 'blob',
      observe: 'response',
    });
  }
}