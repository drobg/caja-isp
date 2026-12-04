import { HttpClient, HttpContext, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { SKIP_ERROR_TOAST } from '../../../core/http/http-context';
import { PagedResult } from '../../../core/models/api.models';
import { Client, CreateClientRequest, UpdateClientRequest } from '../../../shared/models/client.models';

@Service()
export class ClientsService {
  private readonly http = inject(HttpClient);
  readonly baseUrl = `${environment.apiUrl}/clients`;
  readonly bulkUrl = `${this.baseUrl}/bulk`;
  readonly bulkTemplateUrl = `${this.baseUrl}/bulk/template`;

  search(page: number, pageSize: number, search?: string | null, isActive?: boolean | null): Observable<PagedResult<Client>> {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (search?.trim()) params = params.set('search', search.trim());
    if (isActive !== null && isActive !== undefined) params = params.set('isActive', isActive);
    return this.http.get<PagedResult<Client>>(this.baseUrl, { params });
  }

  /** Búsqueda exacta por identificación. El 404 (no registrado) lo maneja quien llama, sin toast. */
  getByIdentification(identification: string): Observable<Client> {
    return this.http.get<Client>(`${this.baseUrl}/by-identification/${encodeURIComponent(identification)}`, {
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
    });
  }

  create(request: CreateClientRequest): Observable<Client> {
    return this.http.post<Client>(this.baseUrl, request);
  }

  update(id: number, request: UpdateClientRequest): Observable<Client> {
    return this.http.put<Client>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, isActive: boolean): Observable<Client> {
    return this.http.patch<Client>(`${this.baseUrl}/${id}/status`, { isActive });
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
