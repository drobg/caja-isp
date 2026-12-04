import { inject } from '@angular/core';
import { CanActivateFn, CanMatchFn, Router } from '@angular/router';
import { MessageService } from '@openng/optimus-ui/api';
import { Role } from '../models/auth.models';
import { AuthService } from '../services/auth.service';

/** Rutas privadas: sin sesión redirige al login conservando la URL solicitada. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  if (auth.isAuthenticated()) return true;
  return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

/** Login y recuperación de contraseña: con sesión iniciada no tiene sentido mostrarlos. */
export const guestGuard: CanActivateFn = () =>
  inject(AuthService).isAuthenticated() ? inject(Router).createUrlTree(['/home']) : true;

/**
 * Rutas por rol (data.roles). Se usa con canMatch para que el módulo lazy de otro rol ni siquiera se descargue.
 * Sin permiso: avisa y lleva a /forbidden.
 */
export const roleGuard: CanMatchFn = (route) => {
  const auth = inject(AuthService);
  const roles = (route.data?.['roles'] as Role[] | undefined) ?? [];
  if (roles.length === 0 || auth.hasRole(...roles)) return true;

  inject(MessageService).add({
    severity: 'warn',
    summary: 'Acceso denegado',
    detail: 'Su rol no tiene acceso a esa sección.',
    life: 5000,
  });
  return inject(Router).createUrlTree(['/forbidden']);
};
