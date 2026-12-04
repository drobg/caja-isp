import { FormControl, FormGroup, ValidatorFn } from '@angular/forms';
import { CreateClientRequest } from '../models/client.models';
import { AppValidators, ValidationMessages } from '../validators/app-validators';

export type ClientForm = FormGroup<{ [K in keyof CreateClientRequest]: FormControl<string> }>;

const control = (validator: ValidatorFn) => new FormControl('', { nonNullable: true, validators: validator });

/** Formulario del cliente con las reglas del enunciado (mismos mensajes que CreateClientRequestValidator). */
export function createClientForm(): ClientForm {
  return new FormGroup({
    names: control(AppValidators.personName('Los nombres')),
    lastnames: control(AppValidators.personName('Los apellidos')),
    identification: control(AppValidators.identification),
    email: control(AppValidators.email),
    phoneNumber: control(AppValidators.phone),
    address: control(AppValidators.lengthBetween20And100(ValidationMessages.addressLength)),
    referenceAddress: control(AppValidators.lengthBetween20And100(ValidationMessages.referenceLength)),
  });
}

/** Valores del formulario sin espacios sobrantes, listos para la API. */
export function clientRequest(form: ClientForm): CreateClientRequest {
  const v = form.getRawValue();
  return {
    names: v.names.trim(),
    lastnames: v.lastnames.trim(),
    identification: v.identification.trim(),
    email: v.email.trim(),
    phoneNumber: v.phoneNumber.trim(),
    address: v.address.trim(),
    referenceAddress: v.referenceAddress.trim(),
  };
}
