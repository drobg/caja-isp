import { HttpContext, HttpContextToken } from '@angular/common/http';

/** La petición maneja su propio error (p. ej. el login lo muestra en el formulario): no mostrar toast. */
export const SKIP_ERROR_TOAST = new HttpContextToken<boolean>(() => false);

/** Petición en segundo plano: no activar el indicador de carga global. */
export const SKIP_LOADING = new HttpContextToken<boolean>(() => false);

export const skipErrorToast = (context = new HttpContext()) => context.set(SKIP_ERROR_TOAST, true);
