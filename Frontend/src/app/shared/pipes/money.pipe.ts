import { Pipe, PipeTransform } from '@angular/core';
import { formatMoney } from '../utils/money';

/** {{ monto | money }} → $1,234.50 (ver formatMoney). */
@Pipe({ name: 'money', standalone: false })
export class MoneyPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return formatMoney(value);
  }
}
