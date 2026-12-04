import { Directive, ElementRef, forwardRef, inject } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

/**
 * Campo de dinero (USD) que acepta punto o coma como separador decimal: "27.5" y "27,5" valen 27.50.
 * Reemplaza a p-inputnumber en montos porque con el locale es-EC este solo acepta coma y toma el punto
 * como separador de miles ("27.5" → 275).
 *
 * Mientras se escribe solo se quitan los caracteres que no son dígitos, punto o coma (el texto no se
 * reescribe, para no romper "1,234.50" a medio escribir). El valor se calcula con parse(): si el texto
 * trae punto y coma a la vez, el último separador es el decimal y los otros se ignoran como separadores
 * de miles ("1,234.50" y "1.234,50" valen 1234.50). Máximo 2 decimales. El valor del control es un
 * number (o null si está vacío) y al salir del campo se muestra normalizado ("1234.50").
 */
@Directive({
  selector: 'input[appMoney]',
  standalone: false,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => MoneyInputDirective), multi: true }],
  host: {
    type: 'text',
    inputmode: 'decimal',
    autocomplete: 'off',
    placeholder: '0.00',
    '(input)': 'onInput()',
    '(blur)': 'onBlur()',
  },
})
export class MoneyInputDirective implements ControlValueAccessor {
  private readonly input = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  private value: number | null = null;
  private onChange: (value: number | null) => void = () => undefined;
  private onTouched: () => void = () => undefined;

  writeValue(value: number | null | undefined): void {
    this.value = value ?? null;
    this.input.value = this.value === null ? '' : this.value.toFixed(2);
  }

  registerOnChange(fn: (value: number | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.input.disabled = disabled;
  }

  onInput(): void {
    const raw = this.input.value;
    const text = raw.replace(/[^0-9.,]/g, '');
    if (text !== raw) this.input.value = text;
    this.value = MoneyInputDirective.parse(text);
    this.onChange(this.value);
  }

  onBlur(): void {
    if (this.value !== null) this.input.value = this.value.toFixed(2);
    this.onTouched();
  }

  /**
   * Texto → monto (o null si no hay dígitos).
   * - Punto y coma a la vez: el último separador es el decimal; los demás son de miles y se ignoran.
   * - Un solo tipo de separador: el primero es el decimal y los repetidos se ignoran ("27.5" o "27,5").
   * Los decimales se truncan a 2.
   */
  static parse(text: string): number | null {
    const cleaned = text.replace(/[^0-9.,]/g, '');
    if (!/[0-9]/.test(cleaned)) return null;

    const mixed = cleaned.includes('.') && cleaned.includes(',');
    const index = mixed ? Math.max(cleaned.lastIndexOf('.'), cleaned.lastIndexOf(',')) : cleaned.search(/[.,]/);
    if (index < 0) return Number(cleaned);

    const integer = cleaned.slice(0, index).replace(/[.,]/g, '') || '0';
    const decimals = cleaned.slice(index + 1).replace(/[.,]/g, '').slice(0, 2);
    return Number(decimals ? `${integer}.${decimals}` : integer);
  }
}
