import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { clientRequest, createClientForm } from '../../../../shared/forms/client-form';
import { Client } from '../../../../shared/models/client.models';
import { ClientsService } from '../../services/clients.service';

/** Alta y edición de cliente. La identificación es única y no se edita. */
@Component({
  selector: 'app-client-dialog',
  standalone: false,
  template: `
    <p-dialog [header]="isEdit() ? 'Editar cliente' : 'Nuevo cliente'" [(visible)]="visible" [modal]="true" [draggable]="false"
      [style]="{ width: 'min(44rem, 95vw)' }">
      <app-client-form-fields [form]="form" [lockIdentification]="isEdit()" />
      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
        <p-button label="Guardar" icon="pi pi-check" [loading]="saving()" [disabled]="form.invalid || saving()" (onClick)="save()" />
      </ng-template>
    </p-dialog>
  `,
})
export class ClientDialogComponent {
  private readonly service = inject(ClientsService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly client = input<Client | null>(null);
  readonly saved = output<Client>();
  readonly isEdit = computed(() => this.client() !== null);
  readonly saving = signal(false);
  readonly form = createClientForm();

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      const c = this.client();
      this.form.reset({
        names: c?.names ?? '',
        lastnames: c?.lastnames ?? '',
        identification: c?.identification ?? '',
        email: c?.email ?? '',
        phoneNumber: c?.phoneNumber ?? '',
        address: c?.address ?? '',
        referenceAddress: c?.referenceAddress ?? '',
      });
      if (c) this.form.controls.identification.disable();
      else this.form.controls.identification.enable();
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { identification, ...data } = clientRequest(this.form);
    const client = this.client();
    this.saving.set(true);
    (client ? this.service.update(client.id, data) : this.service.create({ ...data, identification })).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.messages.add({
          severity: 'success',
          summary: client ? 'Cliente actualizado' : 'Cliente registrado',
          detail: `${saved.names} ${saved.lastnames} (${saved.identification}).`,
        });
        this.saved.emit(saved);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
