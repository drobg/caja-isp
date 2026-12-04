import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { Cash } from '../../../cashes/models/cash.models';
import { Turn } from '../../models/turn.models';
import { TurnsService } from '../../services/turns.service';

/** Reasigna un turno pendiente a otra caja activa con cajeros. */
@Component({
  selector: 'app-turn-reassign-dialog',
  standalone: false,
  template: `
    <p-dialog [header]="'Reasignar turno ' + (turn()?.code ?? '')" [(visible)]="visible" [modal]="true" [draggable]="false"
      [style]="{ width: 'min(28rem, 95vw)' }">
      <p class="hint">Caja actual: <strong>{{ turn()?.cash }}</strong></p>
      <div class="field">
        <label for="r-cash">Nueva caja</label>
        <p-select inputId="r-cash" [options]="options()" [(ngModel)]="cashId" optionLabel="label" optionValue="value"
          placeholder="Seleccione la caja" emptyMessage="No hay otra caja disponible" appendTo="body" fluid />
      </div>
      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
        <p-button label="Reasignar" icon="pi pi-arrow-right-arrow-left" [loading]="saving()" [disabled]="!cashId() || saving()" (onClick)="save()" />
      </ng-template>
    </p-dialog>
  `,
})
export class TurnReassignDialogComponent {
  private readonly service = inject(TurnsService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly turn = input<Turn | null>(null);
  readonly cashes = input<Cash[]>([]);
  readonly reassigned = output<Turn>();
  readonly cashId = signal<number | null>(null);
  readonly saving = signal(false);

  readonly options = computed(() =>
    this.cashes()
      .filter((c) => c.active && c.users.length > 0 && c.id !== this.turn()?.cashId)
      .map((c) => ({ label: c.description, value: c.id })),
  );

  constructor() {
    effect(() => {
      if (this.visible()) this.cashId.set(null);
    });
  }

  save(): void {
    const turn = this.turn();
    const cashId = this.cashId();
    if (!turn || !cashId) return;
    this.saving.set(true);
    this.service.reassign(turn.id, cashId).subscribe({
      next: (updated) => {
        this.saving.set(false);
        this.messages.add({ severity: 'success', summary: 'Turno reasignado', detail: `${updated.code} ahora está en ${updated.cash}.` });
        this.reassigned.emit(updated);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
