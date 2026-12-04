import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../core/models/api.models';
import { CatalogItem } from '../../../shared/models/shared.models';
import { Cash } from '../../cashes/models/cash.models';
import { Turn, TurnQuery } from '../models/turn.models';

@Service()
export class TurnsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/turns`;

  search(query: TurnQuery): Observable<PagedResult<Turn>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize).set('date', query.date);
    if (query.cashId) params = params.set('cashId', query.cashId);
    if (query.status) params = params.set('status', query.status);
    if (query.attentionType) params = params.set('attentionType', query.attentionType);
    return this.http.get<PagedResult<Turn>>(this.baseUrl, { params });
  }

  create(attentionTypeId: string, cashId: number): Observable<Turn> {
    return this.http.post<Turn>(this.baseUrl, { attentionTypeId, cashId });
  }

  reassign(id: number, cashId: number): Observable<Turn> {
    return this.http.patch<Turn>(`${this.baseUrl}/${id}/cash`, { cashId });
  }

  cancel(id: number): Observable<Turn> {
    return this.http.post<Turn>(`${this.baseUrl}/${id}/cancel`, null);
  }

  attentionTypes(): Observable<CatalogItem[]> {
    return this.http.get<CatalogItem[]>(`${environment.apiUrl}/catalogs/attention-types`);
  }

  cashes(): Observable<Cash[]> {
    return this.http.get<Cash[]>(`${environment.apiUrl}/cashes`);
  }
}
