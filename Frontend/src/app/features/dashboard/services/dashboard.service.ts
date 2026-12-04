import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { DashboardIndicators } from '../models/dashboard.models';

@Service()
export class DashboardService {
  private readonly http = inject(HttpClient);

  /** Fechas "yyyy-MM-dd" (día de negocio). Sin fechas la API usa hoy; rango máximo 366 días. */
  indicators(from: string, to: string): Observable<DashboardIndicators> {
    const params = new HttpParams().set('from', from).set('to', to);
    return this.http.get<DashboardIndicators>(`${environment.apiUrl}/dashboard/indicators`, { params });
  }
}
