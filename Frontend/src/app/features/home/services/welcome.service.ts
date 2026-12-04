import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { WelcomeResponse } from '../models/welcome.models';

@Service()
export class WelcomeService {
  private readonly http = inject(HttpClient);

  get(): Observable<WelcomeResponse> {
    return this.http.get<WelcomeResponse>(`${environment.apiUrl}/dashboard/welcome`);
  }
}
