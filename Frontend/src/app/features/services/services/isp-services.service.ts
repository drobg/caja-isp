import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { IspService, SaveServiceRequest } from '../models/service.models';

/** Catálogo de servicios (planes de internet). */
@Service()
export class IspServicesService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/catalogs/services`;

  list(): Observable<IspService[]> {
    return this.http.get<IspService[]>(this.baseUrl);
  }

  create(request: SaveServiceRequest): Observable<IspService> {
    return this.http.post<IspService>(this.baseUrl, request);
  }

  update(id: number, request: SaveServiceRequest): Observable<IspService> {
    return this.http.put<IspService>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
