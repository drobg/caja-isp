import { Component, input } from '@angular/core';
import { ClientForm } from '../../forms/client-form';

/** Campos del cliente (alta/edición en Clientes y cliente nuevo al contratar en Procesos de caja). */
@Component({
  selector: 'app-client-form-fields',
  standalone: false,
  template: `
    <div [formGroup]="form()" class="form-grid">
      <div class="field">
        <label [for]="prefix() + 'identification'">Identificación</label>
        <input pInputText [id]="prefix() + 'identification'" formControlName="identification" maxlength="13" inputmode="numeric" fluid
          [invalid]="!!(form().controls.identification | fieldError)" />
        @if (form().controls.identification | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        @else if (lockIdentification()) { <small class="field-help">La identificación no se puede modificar.</small> }
        @else { <small class="field-help">Cédula o RUC: 10 a 13 dígitos.</small> }
      </div>
      <div class="field">
        <label [for]="prefix() + 'email'">Correo electrónico</label>
        <input pInputText [id]="prefix() + 'email'" type="email" formControlName="email" maxlength="120" fluid
          [invalid]="!!(form().controls.email | fieldError)" />
        @if (form().controls.email | fieldError; as m) { <small class="field-error">{{ m }}</small> }
      </div>
      <div class="field">
        <label [for]="prefix() + 'names'">Nombres</label>
        <input pInputText [id]="prefix() + 'names'" formControlName="names" maxlength="50" fluid
          [invalid]="!!(form().controls.names | fieldError)" />
        @if (form().controls.names | fieldError; as m) { <small class="field-error">{{ m }}</small> }
      </div>
      <div class="field">
        <label [for]="prefix() + 'lastnames'">Apellidos</label>
        <input pInputText [id]="prefix() + 'lastnames'" formControlName="lastnames" maxlength="50" fluid
          [invalid]="!!(form().controls.lastnames | fieldError)" />
        @if (form().controls.lastnames | fieldError; as m) { <small class="field-error">{{ m }}</small> }
      </div>
      <div class="field">
        <label [for]="prefix() + 'phone'">Teléfono</label>
        <input pInputText [id]="prefix() + 'phone'" formControlName="phoneNumber" maxlength="13" inputmode="tel" placeholder="09XXXXXXXX" fluid
          [invalid]="!!(form().controls.phoneNumber | fieldError)" />
        @if (form().controls.phoneNumber | fieldError; as m) { <small class="field-error">{{ m }}</small> }
      </div>
      <div class="field field--full">
        <label [for]="prefix() + 'address'">Dirección</label>
        <input pInputText [id]="prefix() + 'address'" formControlName="address" maxlength="100" fluid
          [invalid]="!!(form().controls.address | fieldError)" />
        @if (form().controls.address | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        @else { <small class="field-help">{{ form().controls.address.value.trim().length }}/100 · mínimo 20 caracteres.</small> }
      </div>
      <div class="field field--full">
        <label [for]="prefix() + 'reference'">Referencia de la dirección</label>
        <input pInputText [id]="prefix() + 'reference'" formControlName="referenceAddress" maxlength="100" fluid
          [invalid]="!!(form().controls.referenceAddress | fieldError)" />
        @if (form().controls.referenceAddress | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        @else { <small class="field-help">{{ form().controls.referenceAddress.value.trim().length }}/100 · mínimo 20 caracteres.</small> }
      </div>
    </div>
  `,
})
export class ClientFormFieldsComponent {
  readonly form = input.required<ClientForm>();
  /** En edición la identificación (clave de negocio) se muestra deshabilitada. */
  readonly lockIdentification = input(false);
  /** Prefijo de ids para no repetirlos si hay dos formularios en la misma página. */
  readonly prefix = input('cl-');
}
