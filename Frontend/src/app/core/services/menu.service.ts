import { HttpClient } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { Observable, of, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { MenuItemResponse } from '../models/api.models';

/** Menú del rol del usuario, cargado desde la base de datos (GET /api/menu). Se cachea durante la sesión. */
@Service()
export class MenuService {
  private readonly http = inject(HttpClient);
  private readonly loaded = signal(false);

  readonly items = signal<MenuItemResponse[]>([]);

  load(): Observable<MenuItemResponse[]> {
    if (this.loaded()) return of(this.items());
    return this.http.get<MenuItemResponse[]>(`${environment.apiUrl}/menu`).pipe(
      tap((items) => {
        this.items.set(items);
        this.loaded.set(true);
      }),
    );
  }

  clear(): void {
    this.items.set([]);
    this.loaded.set(false);
  }
}
