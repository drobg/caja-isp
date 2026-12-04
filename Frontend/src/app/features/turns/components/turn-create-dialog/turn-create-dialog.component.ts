import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormControl, FormGroup } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { Cash } from '../../../cashes/models/cash.models';
import { Turn } from '../../models/turn.models';
import { TurnsService } from '../../services/turns.service';

/**
 * Crea un turno: el código (prefijo del tipo de atención + secuencia diaria de 4 dígitos) lo genera
 * la API con sp_generate_turn_code. Solo se ofrecen cajas activas con al menos un cajero asignado.
 */
@Component({
  selector: 'app-turn-create-dialog',
  standalone: false,
  template: `
    <p-dialog header="Nuevo turno" [(visible)]="visible" [modal]="true" [draggable]="false" [style]="{ width: 'min(30rem, 95vw)' }">
      <form [formGroup]="form" (ngSubmit)="save()" class="form-stack" novalidate>
        <div class="field">
          <label for="t-type">Tipo de atención</label>
          <p-select inputId="t-type" formControlName="attentionTypeId" [options]="typeOptions()" optionLabel="label"
            optionValue="value" placeholder="Seleccione el tipo" appendTo="body" fluid
            [invalid]="!!(form.controls.attentionTypeId | fieldError)" />
          @if (form.controls.attentionTypeId | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        </div>
        <div class="field">
          <label for="t-cash">Caja</label>
          <p-select inputId="t-cash" formControlName="cashId" [options]="cashOptions()" optionLabel="label" optionValue="value"
            placeholder="Seleccione la caja" emptyMessage="No hay cajas activas con cajeros asignados" appendTo="body" fluid
            [invalid]="!!(form.controls.cashId | fieldError)" />
          @if (form.controls.cashId | fieldError; as m) { <small class="field-error">{{ m }}</small> }
        </div>
      </form>
      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
        <p-button label="Generar turno" icon="pi pi-ticket" [loading]="saving()" [disabled]="form.invalid || saving()" (onClick)="save()" />
      </ng-template>
    </p-dialog>
  `,
})
export class TurnCreateDialogComponent {
  private readonly service = inject(TurnsService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly attentionTypes = input<CatalogItem[]>([]);
  readonly cashes = input<Cash[]>([]);
  readonly created = output<Turn>();
  readonly saving = signal(false);

  readonly typeOptions = computed(() =>
    this.attentionTypes().map((t) => ({ label: `${t.id} · ${t.description}`, value: t.id })),
  );
  readonly cashOptions = computed(() =>
    this.cashes()
      .filter((c) => c.active && c.users.length > 0)
      .map((c) => ({ label: `${c.description}${c.openSession ? ' (abierta)' : ' (cerrada)'}`, value: c.id })),
  );

  readonly form = new FormGroup({
    attentionTypeId: new FormControl<string | null>(null, AppValidators.selected('El tipo de atención es obligatorio.')),
    cashId: new FormControl<number | null>(null, AppValidators.selected('La caja es obligatoria.')),
  });

  constructor() {
    effect(() => {
      if (this.visible()) this.form.reset({ attentionTypeId: null, cashId: null });
    });
  }

  save(): void {
    const { attentionTypeId, cashId } = this.form.getRawValue();
    if (this.form.invalid || !attentionTypeId || !cashId) {
      this.form.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.service.create(attentionTypeId, cashId).subscribe({
      next: (turn) => {
        this.saving.set(false);
        this.messages.add({ severity: 'success', summary: `Turno ${turn.code}`, detail: `${turn.attentionType} asignado a ${turn.cash}.`, life: 6000 });
        this.created.emit(turn);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
