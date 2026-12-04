import { Component, computed, inject, signal } from '@angular/core';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { TableLazyLoadEvent } from '@openng/optimus-ui/types/table';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { todayInEcuador, toIsoDate } from '../../../../shared/utils/dates';
import { Cash } from '../../../cashes/models/cash.models';
import { TURN_STATUS_OPTIONS, Turn, TurnStatus, turnStatusSeverity } from '../../models/turn.models';
import { TurnsService } from '../../services/turns.service';

/**
 * Asignación de turnos (GESTOR): genera turnos por tipo de atención y caja, los reasigna a otra caja
 * mientras estén pendientes y los anula. Listado del día de negocio con filtros.
 */
@Component({
  selector: 'app-turn-board',
  standalone: false,
  templateUrl: './turn-board.component.html',
})
export class TurnBoardComponent {
  private readonly service = inject(TurnsService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly today = todayInEcuador();
  readonly statusOptions = TURN_STATUS_OPTIONS;
  readonly severity = turnStatusSeverity;

  readonly attentionTypes = signal<CatalogItem[]>([]);
  readonly cashes = signal<Cash[]>([]);
  readonly typeOptions = computed(() => this.attentionTypes().map((t) => ({ label: t.description, value: t.id })));
  readonly cashOptions = computed(() => this.cashes().map((c) => ({ label: c.description, value: c.id })));
  readonly isToday = computed(() => toIsoDate(this.date()) === toIsoDate(this.today));

  readonly date = signal<Date>(this.today);
  readonly cashId = signal<number | null>(null);
  readonly status = signal<string | null>(null);
  readonly attentionType = signal<string | null>(null);

  readonly turns = signal<Turn[]>([]);
  readonly total = signal(0);
  readonly loading = signal(false);
  readonly first = signal(0);
  readonly rows = signal(20);

  readonly createVisible = signal(false);
  readonly reassignVisible = signal(false);
  readonly selected = signal<Turn | null>(null);

  constructor() {
    this.service.attentionTypes().subscribe((types) => this.attentionTypes.set(types));
    this.loadCashes();
  }

  loadCashes(): void {
    this.service.cashes().subscribe((cashes) => this.cashes.set(cashes));
  }

  onLazyLoad(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.rows.set(event.rows ?? 20);
    this.load();
  }

  reload(): void {
    this.first.set(0);
    this.load();
  }

  refresh(): void {
    this.loadCashes();
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.service
      .search({
        page: Math.floor(this.first() / this.rows()) + 1,
        pageSize: this.rows(),
        date: toIsoDate(this.date() ?? this.today),
        cashId: this.cashId(),
        status: this.status(),
        attentionType: this.attentionType(),
      })
      .subscribe({
        next: (result) => {
          this.turns.set(result.items);
          this.total.set(result.total);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  openCreate(): void {
    this.loadCashes();
    this.createVisible.set(true);
  }

  openReassign(turn: Turn): void {
    this.selected.set(turn);
    this.reassignVisible.set(true);
  }

  canReassign(turn: Turn): boolean {
    return turn.status === TurnStatus.Pending;
  }

  canCancel(turn: Turn): boolean {
    return turn.status === TurnStatus.Pending || turn.status === TurnStatus.Called;
  }

  cancel(turn: Turn): void {
    this.confirm.confirm({
      header: 'Anular turno',
      message: `¿Anular el turno ${turn.code} de ${turn.cash}?`,
      icon: 'pi pi-ban',
      acceptLabel: 'Anular',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.cancel(turn.id).subscribe((cancelled) => {
          this.messages.add({ severity: 'success', summary: 'Turno anulado', detail: `${cancelled.code} fue anulado.` });
          this.load();
        }),
    });
  }
}
