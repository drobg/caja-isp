import { Component, computed, inject, signal } from '@angular/core';
import { ConfirmationService, MenuItem, MessageService } from '@openng/optimus-ui/api';
import { Menu } from '@openng/optimus-ui/menu';
import { TableLazyLoadEvent } from '@openng/optimus-ui/types/table';
import { Subject, debounceTime, distinctUntilChanged } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../../../core/services/auth.service';
import {
  MANAGED_ROLE_OPTIONS,
  USER_BULK_COLUMNS,
  USER_STATUS_OPTIONS,
  User,
  UserStatus,
  userStatusSeverity,
} from '../../models/user.models';
import { UsersService } from '../../services/users.service';

/**
 * Usuarios GESTOR y CAJERO. ADMIN: crea (activos), edita, cambia estado, aprueba, elimina y carga masiva.
 * GESTOR: consulta y crea usuarios pendientes de aprobación.
 */
@Component({
  selector: 'app-user-list',
  standalone: false,
  templateUrl: './user-list.component.html',
})
export class UserListComponent {
  private readonly service = inject(UsersService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly isAdmin = inject(AuthService).hasRole('ADMIN');
  readonly statusOptions = USER_STATUS_OPTIONS;
  readonly roleOptions = MANAGED_ROLE_OPTIONS;
  readonly bulkColumns = USER_BULK_COLUMNS;
  readonly bulkUrl = this.service.bulkUrl;
  readonly bulkTemplateUrl = this.service.bulkTemplateUrl;
  readonly severity = userStatusSeverity;

  readonly users = signal<User[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly rows = signal(10);
  readonly first = signal(0);

  readonly search = signal('');
  readonly status = signal<string | null>(null);
  readonly role = signal<string | null>(null);
  readonly hasFilters = computed(() => !!(this.search() || this.status() || this.role()));

  readonly formVisible = signal(false);
  readonly editing = signal<User | null>(null);
  readonly bulkVisible = signal(false);
  readonly statusMenu = signal<MenuItem[]>([]);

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

  onFilter(): void {
    this.reload();
  }

  clearFilters(): void {
    this.search.set('');
    this.status.set(null);
    this.role.set(null);
    this.searchInput.next('');
    this.reload();
  }

  showPending(): void {
    this.status.set(UserStatus.Pending);
    this.reload();
  }

  reload(): void {
    this.first.set(0);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service
      .search({
        page: Math.floor(this.first() / this.rows()) + 1,
        pageSize: this.rows(),
        search: this.search(),
        status: this.status(),
        role: this.role(),
      })
      .subscribe({
        next: (result) => {
          this.users.set(result.items);
          this.total.set(result.total);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  openCreate(): void {
    this.editing.set(null);
    this.formVisible.set(true);
  }

  openEdit(user: User): void {
    this.editing.set(user);
    this.formVisible.set(true);
  }

  openStatusMenu(event: Event, menu: Menu, user: User): void {
    const option = (status: string, label: string, icon: string): MenuItem => ({
      label,
      icon,
      disabled: user.status === status,
      command: () => this.changeStatus(user, status, label),
    });
    this.statusMenu.set([
      option(UserStatus.Active, user.status === UserStatus.Blocked ? 'Desbloquear (activar)' : 'Activar', 'pi pi-check-circle'),
      option(UserStatus.Inactive, 'Inactivar', 'pi pi-ban'),
      option(UserStatus.Blocked, 'Bloquear', 'pi pi-lock'),
    ]);
    menu.toggle(event);
  }

  changeStatus(user: User, status: string, label: string): void {
    this.confirm.confirm({
      header: 'Cambiar estado',
      message: `¿${label} al usuario ${user.username}?`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Sí, continuar',
      rejectLabel: 'Cancelar',
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.changeStatus(user.id, status).subscribe((updated) => {
          this.messages.add({ severity: 'success', summary: 'Estado actualizado', detail: `${updated.username}: ${updated.statusDescription}.` });
          this.load();
        }),
    });
  }

  approve(user: User): void {
    this.confirm.confirm({
      header: 'Aprobar usuario',
      message: `¿Aprobar a ${user.username} (${user.role}) creado por ${user.createdByUsername ?? 'un gestor'}? Podrá iniciar sesión.`,
      icon: 'pi pi-user-plus',
      acceptLabel: 'Aprobar',
      rejectLabel: 'Cancelar',
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.approve(user.id).subscribe((approved) => {
          this.messages.add({ severity: 'success', summary: 'Usuario aprobado', detail: `${approved.username} ya puede iniciar sesión.` });
          this.load();
        }),
    });
  }

  remove(user: User): void {
    this.confirm.confirm({
      header: 'Eliminar usuario',
      message: `¿Eliminar al usuario ${user.username}? Dejará de aparecer en el sistema y no podrá iniciar sesión.`,
      icon: 'pi pi-trash',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.delete(user.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Usuario eliminado', detail: `${user.username} fue eliminado.` });
          this.load();
        }),
    });
  }
}
