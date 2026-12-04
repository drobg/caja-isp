import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { User } from '../../../users/models/user.models';
import { Cash } from '../../models/cash.models';
import { CashesService } from '../../services/cashes.service';

/** Asigna un cajero activo a la caja (máx. 2 por caja; la API valida y responde 409 si se supera). */
@Component({
  selector: 'app-assign-cashier-dialog',
  standalone: false,
  template: `
    <p-dialog [header]="'Asignar cajero a ' + (cash()?.description ?? '')" [(visible)]="visible" [modal]="true"
      [draggable]="false" [style]="{ width: 'min(30rem, 95vw)' }">
      <div class="field">
        <label for="assign-cashier">Cajero</label>
        <p-select inputId="assign-cashier" [options]="candidates()" [(ngModel)]="selected" optionValue="id"
          optionLabel="label" [filter]="true" filterBy="label" placeholder="Seleccione un cajero activo"
          emptyMessage="No hay cajeros activos disponibles" emptyFilterMessage="Sin resultados" appendTo="body" fluid
          [loading]="loading()" />
        <small class="field-help">Solo se listan cajeros activos que aún no están asignados a esta caja.</small>
      </div>
      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="visible.set(false)" />
        <p-button label="Asignar" icon="pi pi-user-plus" [loading]="saving()" [disabled]="!selected() || saving()" (onClick)="assign()" />
      </ng-template>
    </p-dialog>
  `,
})
export class AssignCashierDialogComponent {
  private readonly service = inject(CashesService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly cash = input<Cash | null>(null);
  readonly assigned = output<Cash>();

  readonly cashiers = signal<User[]>([]);
  readonly selected = signal<number | null>(null);
  readonly loading = signal(false);
  readonly saving = signal(false);
  readonly candidates = computed(() => {
    const assignedIds = new Set(this.cash()?.users.map((u) => u.userId) ?? []);
    return this.cashiers()
      .filter((u) => !assignedIds.has(u.id))
      .map((u) => ({ id: u.id, label: `${u.names} ${u.lastnames} (${u.username})` }));
  });

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      this.selected.set(null);
      this.loading.set(true);
      this.service.activeCashiers().subscribe({
        next: (users) => {
          this.cashiers.set(users);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
    });
  }

  assign(): void {
    const cash = this.cash();
    const userId = this.selected();
    if (!cash || !userId) return;
    this.saving.set(true);
    this.service.assignCashier(cash.id, userId).subscribe({
      next: (updated) => {
        this.saving.set(false);
        this.messages.add({ severity: 'success', summary: 'Cajero asignado', detail: `Asignado a ${updated.description}.` });
        this.assigned.emit(updated);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
