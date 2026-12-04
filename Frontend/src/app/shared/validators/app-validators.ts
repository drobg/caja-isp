import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

/**
 * Reglas del enunciado con los MISMOS mensajes que el backend (CajaIsp.Domain.Rules.DomainRules y
 * los validadores de FluentValidation). Cada validador devuelve { clave: mensaje } para que el
 * pipe fieldError muestre el texto directamente.
 */
export const ValidationMessages = {
  usernameRequired: 'El nombre de usuario es obligatorio.',
  usernameLength: 'El nombre de usuario debe tener entre 8 y 20 caracteres.',
  usernameFormat: 'El nombre de usuario solo admite letras y números, y debe contener al menos una letra y un número.',
  passwordRequired: 'La contraseña es obligatoria.',
  passwordLength: 'La contraseña debe tener entre 8 y 30 caracteres.',
  passwordFormat: 'La contraseña debe tener al menos un número y una letra mayúscula.',
  passwordsMismatch: 'Las contraseñas no coinciden.',
  emailRequired: 'El correo electrónico es obligatorio.',
  emailFormat: 'El correo electrónico no es válido.',
  identificationRequired: 'La identificación es obligatoria.',
  identificationFormat: 'La identificación debe tener entre 10 y 13 dígitos, solo números.',
  phoneRequired: 'El teléfono es obligatorio.',
  phoneFormat: 'El teléfono debe tener al menos 10 dígitos, solo números y empezar con 09.',
  addressLength: 'La dirección debe tener entre 20 y 100 caracteres.',
  referenceLength: 'La referencia de la dirección debe tener entre 20 y 100 caracteres.',
} as const;

const USERNAME = /^(?=.*[A-Za-z])(?=.*[0-9])[A-Za-z0-9]+$/;
const PASSWORD = /^(?=.*[0-9])(?=.*[A-Z]).+$/;
const IDENTIFICATION = /^[0-9]{10,13}$/;
const PHONE = /^09[0-9]{8,11}$/;
const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

const valueOf = (control: AbstractControl): string => (control.value ?? '').toString();
const isEmpty = (control: AbstractControl): boolean => valueOf(control).trim().length === 0;

export class AppValidators {
  /** Obligatorio con mensaje propio (Validators.required no lleva texto). */
  static required(message: string): ValidatorFn {
    return (control) => (isEmpty(control) ? { required: message } : null);
  }

  /** 8–20, solo letras y números, al menos una letra y un número. */
  static username(control: AbstractControl): ValidationErrors | null {
    if (isEmpty(control)) return { required: ValidationMessages.usernameRequired };
    const value = valueOf(control);
    if (value.length < 8 || value.length > 20) return { usernameLength: ValidationMessages.usernameLength };
    if (!USERNAME.test(value)) return { usernameFormat: ValidationMessages.usernameFormat };
    return null;
  }

  /** 8–30, al menos un número y una mayúscula. */
  static password(control: AbstractControl): ValidationErrors | null {
    if (isEmpty(control)) return { required: ValidationMessages.passwordRequired };
    const value = valueOf(control);
    if (value.length < 8 || value.length > 30) return { passwordLength: ValidationMessages.passwordLength };
    if (!PASSWORD.test(value)) return { passwordFormat: ValidationMessages.passwordFormat };
    return null;
  }

  static email(control: AbstractControl): ValidationErrors | null {
    if (isEmpty(control)) return { required: ValidationMessages.emailRequired };
    const value = valueOf(control).trim();
    return value.length <= 120 && EMAIL.test(value) ? null : { email: ValidationMessages.emailFormat };
  }

  /** Solo números, 10–13 dígitos. */
  static identification(control: AbstractControl): ValidationErrors | null {
    if (isEmpty(control)) return { required: ValidationMessages.identificationRequired };
    return IDENTIFICATION.test(valueOf(control)) ? null : { identification: ValidationMessages.identificationFormat };
  }

  /** Solo números, ≥ 10 dígitos y empieza con 09. */
  static phone(control: AbstractControl): ValidationErrors | null {
    if (isEmpty(control)) return { required: ValidationMessages.phoneRequired };
    return PHONE.test(valueOf(control)) ? null : { phone: ValidationMessages.phoneFormat };
  }

  /** Texto de 20–100 caracteres (dirección y referencia). */
  static lengthBetween20And100(message: string): ValidatorFn {
    return (control) => {
      const length = valueOf(control).trim().length;
      return length >= 20 && length <= 100 ? null : { length: message };
    };
  }

  /** Obligatorio y con longitud máxima (nombres, descripciones). Mensajes como en FluentValidation. */
  static requiredMax(requiredMessage: string, max: number, maxMessage: string): ValidatorFn {
    return (control) => {
      if (isEmpty(control)) return { required: requiredMessage };
      return valueOf(control).trim().length > max ? { maxLength: maxMessage } : null;
    };
  }

  /** Nombres y apellidos: obligatorio y máximo 50 (mismo texto que UserRules.ValidPersonName). */
  static personName(field: string): ValidatorFn {
    return AppValidators.requiredMax(`${field} es obligatorio.`, 50, `${field} no puede superar 50 caracteres.`);
  }

  /** Número obligatorio dentro de un rango. */
  static numberBetween(min: number, max: number, message: string, requiredMessage = message): ValidatorFn {
    return (control) => {
      const value = control.value as number | null | undefined;
      if (value === null || value === undefined || Number.isNaN(value)) return { required: requiredMessage };
      return value < min || value > max ? { range: message } : null;
    };
  }

  /** Selección obligatoria (select con valor numérico o texto). */
  static selected(message: string): ValidatorFn {
    return (control) => (control.value === null || control.value === undefined || control.value === '' ? { required: message } : null);
  }

  /** Validador de grupo: el campo `confirm` debe ser igual a `field`. El error se pone en `confirm`. */
  static match(field: string, confirm: string): ValidatorFn {
    return (group) => {
      const target = group.get(confirm);
      if (!target) return null;
      const mismatch = !isEmpty(target) && group.get(field)?.value !== target.value;
      const { mismatch: _previous, ...others } = target.errors ?? {};
      if (mismatch) target.setErrors({ ...others, mismatch: ValidationMessages.passwordsMismatch });
      else target.setErrors(Object.keys(others).length ? others : null);
      return null;
    };
  }
}
