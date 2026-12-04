import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, map } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../core/models/api.models';
import { User } from '../../users/models/user.models';
import { Cash, SaveCashRequest } from '../models/cash.models';

@Service()
export class CashesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/cashes`;

  list(): Observable<Cash[]> {
    return this.http.get<Cash[]>(this.baseUrl);
  }

  create(description: string): Observable<Cash> {
    return this.http.post<Cash>(this.baseUrl, { description });
  }

  update(id: number, request: SaveCashRequest): Observable<Cash> {
    return this.http.put<Cash>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  assignCashier(id: number, userId: number): Observable<Cash> {
    return this.http.post<Cash>(`${this.baseUrl}/${id}/users`, { userId });
  }

  unassignCashier(id: number, userId: number): Observable<Cash> {
    return this.http.delete<Cash>(`${this.baseUrl}/${id}/users/${userId}`);
  }

  forceClose(id: number): Observable<Cash> {
    return this.http.post<Cash>(`${this.baseUrl}/${id}/force-close`, null);
  }

  /** Cajeros activos (candidatos a asignar). La API pagina hasta 100. */
  activeCashiers(): Observable<User[]> {
    const params = new HttpParams().set('role', 'CAJERO').set('status', 'ACT').set('pageSize', 100);
    return this.http.get<PagedResult<User>>(`${environment.apiUrl}/users`, { params }).pipe(map((r) => r.items));
  }
}
