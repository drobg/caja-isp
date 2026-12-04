import { Component, inject, signal } from '@angular/core';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { AuthService } from '../../../../core/services/auth.service';
import { Cash, CashUser, MAX_CASHIERS_PER_CASH } from '../../models/cash.models';
import { CashesService } from '../../services/cashes.service';

/**
 * Cajas. ADMIN: crea, edita (descripción/estado) y elimina. ADMIN y GESTOR: asignan o quitan cajeros
 * (máx. 2 por caja) y pueden forzar el cierre de una caja abandonada.
 */
@Component({
  selector: 'app-cash-list',
  standalone: false,
  templateUrl: './cash-list.component.html',
  styleUrl: './cash-list.component.scss',
})
export class CashListComponent {
  private readonly service = inject(CashesService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly isAdmin = inject(AuthService).hasRole('ADMIN');
  readonly maxCashiers = MAX_CASHIERS_PER_CASH;
  readonly cashes = signal<Cash[] | null>(null);

  readonly formVisible = signal(false);
  readonly assignVisible = signal(false);
  readonly selected = signal<Cash | null>(null);

  constructor() {
    this.load();
  }

  load(): void {
    this.service.list().subscribe({ next: (cashes) => this.cashes.set(cashes), error: () => this.cashes.set([]) });
  }

  openCreate(): void {
    this.selected.set(null);
    this.formVisible.set(true);
  }

  openEdit(cash: Cash): void {
    this.selected.set(cash);
    this.formVisible.set(true);
  }

  openAssign(cash: Cash): void {
    this.selected.set(cash);
    this.assignVisible.set(true);
  }

  unassign(cash: Cash, user: CashUser): void {
    this.confirm.confirm({
      header: 'Quitar cajero',
      message: `¿Quitar a ${user.username} de ${cash.description}?`,
      icon: 'pi pi-user-minus',
      acceptLabel: 'Quitar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.unassignCashier(cash.id, user.userId).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Cajero quitado', detail: `${user.username} ya no está asignado a ${cash.description}.` });
          this.load();
        }),
    });
  }

  forceClose(cash: Cash): void {
    this.confirm.confirm({
      header: 'Forzar cierre',
      message: `${cash.description} está abierta por ${cash.openSession?.username}. ¿Cerrarla para liberarla? Use esta opción solo si la caja quedó abandonada.`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Cerrar caja',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.forceClose(cash.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Caja cerrada', detail: `${cash.description} quedó libre.` });
          this.load();
        }),
    });
  }

  remove(cash: Cash): void {
    this.confirm.confirm({
      header: 'Eliminar caja',
      message: `¿Eliminar ${cash.description}? No debe estar abierta ni tener turnos pendientes.`,
      icon: 'pi pi-trash',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.delete(cash.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Caja eliminada', detail: `${cash.description} fue eliminada.` });
          this.load();
        }),
    });
  }
}
