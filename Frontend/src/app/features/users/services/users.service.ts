import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PagedResult } from '../../../core/models/api.models';
import { CreateUserRequest, UpdateUserRequest, User, UserQuery } from '../models/user.models';

@Service()
export class UsersService {
  private readonly http = inject(HttpClient);
  readonly baseUrl = `${environment.apiUrl}/users`;
  readonly bulkUrl = `${this.baseUrl}/bulk`;
  readonly bulkTemplateUrl = `${this.baseUrl}/bulk/template`;

  search(query: UserQuery): Observable<PagedResult<User>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.search?.trim()) params = params.set('search', query.search.trim());
    if (query.status) params = params.set('status', query.status);
    if (query.role) params = params.set('role', query.role);
    return this.http.get<PagedResult<User>>(this.baseUrl, { params });
  }

  create(request: CreateUserRequest): Observable<User> {
    return this.http.post<User>(this.baseUrl, request);
  }

  update(id: number, request: UpdateUserRequest): Observable<User> {
    return this.http.put<User>(`${this.baseUrl}/${id}`, request);
  }

  changeStatus(id: number, status: string): Observable<User> {
    return this.http.patch<User>(`${this.baseUrl}/${id}/status`, { status });
  }

  approve(id: number): Observable<User> {
    return this.http.post<User>(`${this.baseUrl}/${id}/approve`, null);
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
