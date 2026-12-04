import { HttpClient, HttpContext } from '@angular/common/http';
import { computed, inject, Service, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, finalize, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST, SKIP_LOADING } from '../http/http-context';
import {
  CurrentUser,
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  MessageResponse,
  ResetPasswordRequest,
  Role,
} from '../models/auth.models';
import { MenuService } from './menu.service';

interface StoredSession {
  accessToken: string;
  expiresAt: string;
  user: CurrentUser;
}

const STORAGE_KEY = 'cajaisp.session';

/**
 * Sesión del usuario. El token es un JWE (claims cifradas): el frontend no puede leerlo, así que guarda
 * junto a él los datos del usuario que devuelve la API (login, /me, abrir/cerrar caja).
 * Se persiste en localStorage para sobrevivir a recargas; al vencer se cierra la sesión automáticamente.
 */
@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly menu = inject(MenuService);
  private readonly api = `${environment.apiUrl}/auth`;

  private readonly session = signal<StoredSession | null>(this.restore());
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly role = computed(() => this.user()?.role ?? null);

  constructor() {
    const current = this.session();
    if (current) this.scheduleExpiry(current.expiresAt);
  }

  hasRole(...roles: Role[]): boolean {
    const role = this.role();
    return role !== null && roles.includes(role);
  }

  /** El error lo muestra el formulario de login (no toast). */
  login(request: LoginRequest): Observable<CurrentUser> {
    return this.http
      .post<LoginResponse>(`${this.api}/login`, request, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) })
      .pipe(
        tap((response) => this.applyLoginResponse(response)),
        map((response) => response.user),
      );
  }

  /** Guarda un token nuevo emitido por la API (login, abrir o cerrar caja: el claim cash_id cambia). */
  applyLoginResponse(response: LoginResponse): void {
    const session: StoredSession = { accessToken: response.accessToken, expiresAt: response.expiresAt, user: response.user };
    this.persist(session);
    this.scheduleExpiry(session.expiresAt);
  }

  /** Actualiza los datos del usuario en sesión (p. ej. desde la bienvenida o /me). */
  updateUser(user: CurrentUser): void {
    const current = this.session();
    if (current) this.persist({ ...current, user });
  }

  me(): Observable<CurrentUser> {
    return this.http
      .get<CurrentUser>(`${this.api}/me`, { context: new HttpContext().set(SKIP_LOADING, true) })
      .pipe(tap((user) => this.updateUser(user)));
  }

  /**
   * Cierra la sesión en la API (invalida el token y libera la caja abierta) y localmente.
   * La sesión local se limpia aunque la llamada falle (p. ej. token ya vencido).
   */
  logout(): Observable<void> {
    return this.http
      .post<void>(`${this.api}/logout`, null, { context: new HttpContext().set(SKIP_ERROR_TOAST, true) })
      .pipe(finalize(() => this.endSession()));
  }

  /** Limpia la sesión local y vuelve al login (sesión vencida o invalidada por la API). */
  endSession(reason?: 'expired'): void {
    clearTimeout(this.expiryTimer);
    this.session.set(null);
    this.menu.clear();
    try {
      localStorage.removeItem(STORAGE_KEY);
    } catch {
      /* almacenamiento no disponible: la sesión solo vivía en memoria */
    }
    void this.router.navigate(['/login'], { queryParams: reason ? { reason } : {} });
  }

  forgotPassword(request: ForgotPasswordRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(`${this.api}/forgot-password`, request);
  }

  resetPassword(request: ResetPasswordRequest): Observable<MessageResponse> {
    return this.http.post<MessageResponse>(`${this.api}/reset-password`, request, {
      context: new HttpContext().set(SKIP_ERROR_TOAST, true),
    });
  }

  private persist(session: StoredSession): void {
    this.session.set(session);
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    } catch {
      /* sin almacenamiento la sesión sigue en memoria */
    }
  }

  private restore(): StoredSession | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const session = JSON.parse(raw) as StoredSession;
      if (!session.accessToken || new Date(session.expiresAt).getTime() <= Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      return session;
    } catch {
      return null;
    }
  }

  private scheduleExpiry(expiresAt: string): void {
    clearTimeout(this.expiryTimer);
    const remaining = new Date(expiresAt).getTime() - Date.now();
    // setTimeout admite como máximo ~24,8 días; los tokens duran minutos.
    if (remaining > 0 && remaining < 2_147_483_647) {
      this.expiryTimer = setTimeout(() => this.endSession('expired'), remaining);
    }
  }
}
