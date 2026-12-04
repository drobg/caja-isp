import { Pipe, PipeTransform } from '@angular/core';
import { AbstractControl } from '@angular/forms';

/**
 * Primer mensaje de error de un control, solo si el usuario ya lo tocó o editó (o se intentó enviar el
 * formulario: markAllAsTouched). Los validadores de AppValidators guardan el texto como valor del error.
 *
 * Es impuro a propósito: el estado del control cambia sin que cambie la referencia, y el template del
 * formulario se revisa en cada evento de sus inputs.
 */
@Pipe({ name: 'fieldError', pure: false, standalone: false })
export class FieldErrorPipe implements PipeTransform {
  transform(control: AbstractControl | null | undefined): string | null {
    if (!control || !control.errors || !(control.touched || control.dirty)) return null;
    const first = Object.values(control.errors)[0];
    return typeof first === 'string' ? first : 'Valor inválido.';
  }
}
