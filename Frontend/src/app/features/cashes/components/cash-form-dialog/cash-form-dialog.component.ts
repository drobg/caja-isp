import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { Cash } from '../../models/cash.models';
import { CashesService } from '../../services/cashes.service';

@Component({
  selector: 'app-cash-form-dialog',
  standalone: false,
  template: `
    <p-dialog [header]="isEdit() ? 'Editar caja' : 'Nueva caja'" [(visible)]="visible" [modal]="true" [draggable]="false"
      [style]="{ width: 'min(28rem, 95vw)' }">
      <form [formGroup]="form" (ngSubmit)="save()" class="form-stack" novalidate>
        <div class="field">
          <label for="c-description">Descripción</label>
          <input pInputText id="c-description" formControlName="description" maxlength="50" fluid
            [invalid]="!!(form.controls.description | fieldError)" />
          @if (form.controls.description | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        </div>
        @if (isEdit()) {
          <div class="field field--inline">
            <p-toggleswitch inputId="c-active" formControlName="active" />
            <label for="c-active">Caja activa</label>
          </div>
          <small class="field-help">Una caja inactiva no recibe turnos ni se puede abrir. No se puede inactivar si está abierta o tiene turnos pendientes.</small>
        }
      </form>
      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
        <p-button label="Guardar" icon="pi pi-check" [loading]="saving()" [disabled]="form.invalid || saving()" (onClick)="save()" />
      </ng-template>
    </p-dialog>
  `,
})
export class CashFormDialogComponent {
  private readonly service = inject(CashesService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly cash = input<Cash | null>(null);
  readonly saved = output<Cash>();
  readonly isEdit = computed(() => this.cash() !== null);
  readonly saving = signal(false);

  readonly form = inject(NonNullableFormBuilder).group({
    description: ['', AppValidators.requiredMax('La descripción de la caja es obligatoria.', 50, 'La descripción de la caja no puede superar 50 caracteres.')],
    active: [true],
  });

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      const cash = this.cash();
      this.form.reset({ description: cash?.description ?? '', active: cash?.active ?? true });
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { description, active } = this.form.getRawValue();
    const cash = this.cash();
    const request$ = cash
      ? this.service.update(cash.id, { description: description.trim(), active })
      : this.service.create(description.trim());
    this.saving.set(true);
    request$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.messages.add({ severity: 'success', summary: cash ? 'Caja actualizada' : 'Caja creada', detail: `${saved.description} se guardó correctamente.` });
        this.saved.emit(saved);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
