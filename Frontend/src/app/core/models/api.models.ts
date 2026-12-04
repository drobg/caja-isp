/** Formato de error de la API (RFC 9457 ProblemDetails / ValidationProblemDetails). */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

/** GET /api/menu — árbol de opciones del rol, leído de las tablas menu y rol_menu. */
export interface MenuItemResponse {
  id: number;
  label: string;
  icon: string | null;
  route: string | null;
  order: number;
  children: MenuItemResponse[];
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}
