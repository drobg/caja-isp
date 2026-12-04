import { Component, computed, input, output } from '@angular/core';
import { Turn, TurnStatus } from '../../../turns/models/turn.models';

/** Cola de la caja abierta: el turno llamado arriba y luego los pendientes en orden de llegada. */
@Component({
  selector: 'app-turn-queue',
  standalone: false,
  template: `
    <p-card styleClass="queue-card">
      <ng-template #title>
        <div class="queue__title">
          <span>Cola de turnos</span>
          <p-badge [value]="pending().length" severity="warn" />
          <span class="queue__spacer"></span>
          <p-button icon="pi pi-refresh" [text]="true" [rounded]="true" size="small" severity="secondary"
            ariaLabel="Actualizar cola" pTooltip="Actualizar" (onClick)="refresh.emit()" />
        </div>
      </ng-template>

      @if (called(); as turn) {
        <div class="queue__called" aria-live="polite">
          <span class="muted">En atención</span>
          <span class="turn-code queue__code">{{ turn.code }}</span>
          <span>{{ turn.attentionType }}</span>
        </div>
      }

      <ul class="queue__list" aria-label="Turnos pendientes">
        @for (turn of pending(); track turn.id; let first = $first) {
          <li>
            <div>
              <span class="turn-code">{{ turn.code }}</span>
              <div class="muted">{{ turn.attentionType }} · {{ turn.date | appDate: 'HH:mm' }}</div>
            </div>
            <p-button [label]="first ? 'Llamar' : ''" icon="pi pi-megaphone" size="small" [outlined]="!first"
              [disabled]="!!called()" [pTooltip]="called() ? 'Finalice el turno en atención primero' : 'Llamar turno'"
              [ariaLabel]="'Llamar ' + turn.code" (onClick)="call.emit(turn)" />
          </li>
        } @empty {
          <li class="muted queue__empty">No hay turnos pendientes en su caja.</li>
        }
      </ul>
    </p-card>
  `,
  styles: `
    .queue__title { display: flex; align-items: center; gap: .5rem; }
    .queue__spacer { flex: 1; }
    .queue__called { display: grid; justify-items: center; gap: .15rem; padding: 1rem; margin-bottom: 1rem;
      border-radius: var(--p-border-radius-lg); background: var(--p-primary-50); text-align: center; }
    .queue__code { font-size: 2rem; color: var(--p-primary-color); }
    .queue__list { display: grid; gap: .5rem; margin: 0; padding: 0; list-style: none; }
    .queue__list li { display: flex; align-items: center; justify-content: space-between; gap: .5rem;
      padding: .6rem .75rem; border: 1px solid var(--p-content-border-color); border-radius: var(--p-border-radius-md); }
    .queue__list li.queue__empty { justify-content: center; border-style: dashed; }
  `,
})
export class TurnQueueComponent {
  readonly turns = input<Turn[]>([]);
  readonly call = output<Turn>();
  readonly refresh = output<void>();

  readonly called = computed(() => this.turns().find((t) => t.status === TurnStatus.Called) ?? null);
  readonly pending = computed(() => this.turns().filter((t) => t.status === TurnStatus.Pending));
}
