import { formatCurrency } from '@angular/common';

/**
 * Formato único de montos en la app: dólares con punto decimal y coma de miles ($1,234.50), igual que
 * se escriben en los campos de dinero (appMoney). Se usa en-US a propósito: es-EC mostraría $1.234,50.
 * en-US viene incluido en Angular, no hace falta registrarlo.
 */
export function formatMoney(value: number | null | undefined): string {
  return value === null || value === undefined ? '' : formatCurrency(value, 'en-US', '$', 'USD', '1.2-2');
}
