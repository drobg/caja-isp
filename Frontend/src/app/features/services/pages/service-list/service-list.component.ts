import { Component, inject, signal } from '@angular/core';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { IspService } from '../../models/service.models';
import { IspServicesService } from '../../services/isp-services.service';

/** Catálogo de servicios (planes de internet) con sus equipos. Solo ADMIN. */
@Component({
  selector: 'app-service-list',
  standalone: false,
  templateUrl: './service-list.component.html',
})
export class ServiceListComponent {
  private readonly service = inject(IspServicesService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly items = signal<IspService[]>([]);
  readonly loading = signal(true);
  readonly formVisible = signal(false);
  readonly editing = signal<IspService | null>(null);

  constructor() {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service.list().subscribe({
      next: (items) => {
        this.items.set(items);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  openCreate(): void {
    this.editing.set(null);
    this.formVisible.set(true);
  }

  openEdit(item: IspService): void {
    this.editing.set(item);
    this.formVisible.set(true);
  }

  remove(item: IspService): void {
    this.confirm.confirm({
      header: 'Eliminar servicio',
      message: `¿Eliminar ${item.name}? No debe tener contratos vigentes.`,
      icon: 'pi pi-trash',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.delete(item.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Servicio eliminado', detail: `${item.name} fue eliminado.` });
          this.load();
        }),
    });
  }
}
