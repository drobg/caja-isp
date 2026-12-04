import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models/api.models';

/**
 * Mensaje legible de un error HTTP. Prioriza los errores de validación (mismos textos que el backend),
 * luego el detail de ProblemDetails y por último un texto según el código.
 */
export function errorMessage(error: unknown): string {
  if (!(error instanceof HttpErrorResponse)) return 'Ocurrió un error inesperado.';
  if (error.status === 0) return 'No se pudo conectar con el servidor. Verifique su conexión e intente nuevamente.';

  const problem = (typeof error.error === 'object' && error.error !== null ? error.error : {}) as ProblemDetails;
  if (problem.errors) {
    const messages = [...new Set(Object.values(problem.errors).flat())];
    if (messages.length > 0) return messages.join(' ');
  }
  if (problem.detail) return problem.detail;

  switch (error.status) {
    case 400: return 'La solicitud tiene datos inválidos.';
    case 401: return 'Su sesión expiró. Inicie sesión nuevamente.';
    case 403: return 'No tiene permisos para realizar esta acción.';
    case 404: return 'El recurso solicitado no existe.';
    case 409: return 'La operación entra en conflicto con el estado actual.';
    case 423: return 'El usuario está bloqueado.';
    case 503: return 'El servicio no está disponible en este momento.';
    default: return 'Ocurrió un error inesperado. Intente nuevamente o contacte al administrador.';
  }
}

/** Título del toast según el código (negocio vs. error técnico). */
export function errorTitle(status: number): string {
  switch (status) {
    case 0: return 'Sin conexión';
    case 400: return 'Datos inválidos';
    case 401: return 'Sesión expirada';
    case 403: return 'Acceso denegado';
    case 404: return 'No encontrado';
    case 409: return 'Conflicto';
    case 423: return 'Usuario bloqueado';
    default: return 'Error';
  }
}
