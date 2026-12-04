import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { TableLazyLoadEvent } from '@openng/optimus-ui/types/table';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { CLIENT_BULK_COLUMNS, Client } from '../../../../shared/models/client.models';
import { ClientsService } from '../../services/clients.service';

/** Mantenimiento de clientes (solo CAJERO): búsqueda por identificación o nombre, alta, edición, estado, eliminación y carga masiva. */
@Component({
  selector: 'app-client-list',
  standalone: false,
  templateUrl: './client-list.component.html',
})
export class ClientListComponent {
  private readonly service = inject(ClientsService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly bulkUrl = this.service.bulkUrl;
  readonly bulkTemplateUrl = this.service.bulkTemplateUrl;
  readonly bulkColumns = CLIENT_BULK_COLUMNS;
  readonly activeOptions = [
    { label: 'Activos', value: true },
    { label: 'Inactivos', value: false },
  ];

  readonly clients = signal<Client[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly first = signal(0);
  readonly rows = signal(10);
  readonly search = signal('');
  readonly isActive = signal<boolean | null>(null);
  readonly hasFilters = computed(() => !!this.search() || this.isActive() !== null);

  readonly dialogVisible = signal(false);
  readonly editing = signal<Client | null>(null);
  readonly bulkVisible = signal(false);

  private readonly searchInput = new Subject<string>();

  constructor() {
    this.searchInput.pipe(debounceTime(400), distinctUntilChanged(), takeUntilDestroyed()).subscribe((value) => {
      this.search.set(value);
      this.reload();
    });
  }

  onLazyLoad(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.rows.set(event.rows ?? 10);
    this.load();
  }

  onSearch(value: string): void {
    this.searchInput.next(value);
  }

  clearFilters(): void {
    this.search.set('');
    this.isActive.set(null);
    this.searchInput.next('');
    this.reload();
  }

  reload(): void {
    this.first.set(0);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const page = Math.floor(this.first() / this.rows()) + 1;
    this.service.search(page, this.rows(), this.search(), this.isActive()).subscribe({
      next: (result) => {
        this.clients.set(result.items);
        this.total.set(result.total);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });
  }

  openCreate(): void {
    this.editing.set(null);
    this.dialogVisible.set(true);
  }

  openEdit(client: Client): void {
    this.editing.set(client);
    this.dialogVisible.set(true);
  }

  toggleStatus(client: Client): void {
    const action = client.isActive ? 'Inactivar' : 'Activar';
    this.confirm.confirm({
      header: `${action} cliente`,
      message: client.isActive
        ? `¿Inactivar a ${client.names} ${client.lastnames}? No podrá contratar servicios mientras esté inactivo.`
        : `¿Activar a ${client.names} ${client.lastnames}?`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: action,
      rejectLabel: 'Cancelar',
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.changeStatus(client.id, !client.isActive).subscribe((updated) => {
          this.messages.add({
            severity: 'success',
            summary: 'Estado actualizado',
            detail: `${updated.names} ${updated.lastnames} está ${updated.isActive ? 'activo' : 'inactivo'}.`,
          });
          this.load();
        }),
    });
  }

  remove(client: Client): void {
    this.confirm.confirm({
      header: 'Eliminar cliente',
      message: `¿Eliminar a ${client.names} ${client.lastnames} (${client.identification})? No debe tener contratos vigentes.`,
      icon: 'pi pi-trash',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.delete(client.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Cliente eliminado', detail: `${client.identification} fue eliminado.` });
          this.load();
        }),
    });
  }
}
