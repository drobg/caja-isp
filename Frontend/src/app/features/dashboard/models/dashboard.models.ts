export interface IndicatorValue {
  indicator: string;
  value: number;
}

export interface IndicatorCategory {
  category: string;
  title: string;
  items: IndicatorValue[];
}

/** GET /api/dashboard/indicators (sp_dashboard_indicators agrupado por categoría). */
export interface DashboardIndicators {
  from: string;
  to: string;
  categories: IndicatorCategory[];
}

/** Categorías que son un conjunto fijo de contadores → tarjetas de cifras. */
export const STAT_CATEGORIES = ['USUARIOS', 'ROLES', 'CAJAS', 'PERIODO'];

/** Categorías que comparan entidades (caja, cajero, gestor) → barras ordenadas. */
export const RANKING_CATEGORIES = ['CAJA', 'CAJERO', 'GESTOR'];

export const CATEGORY_ICONS: Record<string, string> = {
  USUARIOS: 'pi pi-users',
  ROLES: 'pi pi-id-card',
  CAJAS: 'pi pi-desktop',
  PERIODO: 'pi pi-calendar',
};
