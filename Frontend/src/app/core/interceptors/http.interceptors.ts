import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { catchError, finalize, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { SKIP_ERROR_TOAST, SKIP_LOADING } from '../http/http-context';
import { AuthService } from '../services/auth.service';
import { LoadingService } from '../services/loading.service';
import { errorMessage, errorTitle } from '../utils/problem-details';

const isApiRequest = (url: string) => url.startsWith(environment.apiUrl);

/** Adjunta el JWT (JWE) y cabeceras comunes a las peticiones de la API. */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isApiRequest(req.url)) return next(req);

  const token = inject(AuthService).token();
  const headers: Record<string, string> = { Accept: 'application/json', 'Accept-Language': 'es-EC' };
  if (token) headers['Authorization'] = `Bearer ${token}`;
  return next(req.clone({ setHeaders: headers }));
};

/** Indicador de carga global mientras haya peticiones en curso. */
export const loadingInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SKIP_LOADING)) return next(req);
  const loading = inject(LoadingService);
  loading.start();
  return next(req).pipe(finalize(() => loading.stop()));
};

/**
 * Errores de la API → toast con el mensaje de ProblemDetails (mismos textos del backend).
 * 401 con sesión iniciada: el token venció o fue invalidado (logout, bloqueo, inactivación) → vuelve al login.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const messages = inject(MessageService);

  return next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && isApiRequest(req.url)) {
        if (error.status === 401 && auth.isAuthenticated() && !req.url.endsWith('/auth/logout')) {
          auth.endSession('expired');
          return throwError(() => error);
        }
        if (!req.context.get(SKIP_ERROR_TOAST)) {
          messages.add({
            severity: error.status === 409 || error.status === 423 ? 'warn' : 'error',
            summary: errorTitle(error.status),
            detail: errorMessage(error),
            life: 6000,
          });
        }
      }
      return throwError(() => error);
    }),
  );
};
