import { formatDate } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';
import { environment } from '../../../environments/environment';

const HAS_OFFSET = /(Z|[+-]\d{2}:?\d{2})$/i;

/**
 * Fecha de la API en hora de Ecuador. El backend guarda UTC pero EF devuelve las fechas sin zona
 * ("2026-12-04T15:00:00"), y el navegador las tomaría como hora local: aquí se interpretan como UTC.
 */
@Pipe({ name: 'appDate', standalone: false })
export class AppDatePipe implements PipeTransform {
  private readonly locale = inject(LOCALE_ID);

  transform(value: string | Date | null | undefined, format = 'dd/MM/yyyy HH:mm'): string {
    if (!value) return '';
    const date = typeof value === 'string' && !HAS_OFFSET.test(value) && value.includes('T') ? `${value}Z` : value;
    return formatDate(date, format, this.locale, environment.timezone);
  }
}
