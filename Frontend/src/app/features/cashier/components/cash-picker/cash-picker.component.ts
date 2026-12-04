import { Component, input, output } from '@angular/core';
import { Cash } from '../../../cashes/models/cash.models';

/** Cajas asignadas al cajero para abrir una. Si otro cajero la tiene abierta, no se puede abrir (409 en la API). */
@Component({
  selector: 'app-cash-picker',
  standalone: false,
  template: `
    <div class="empty-state empty-state--compact">
      <i class="pi pi-desktop" aria-hidden="true"></i>
      <h2>Abra una caja para empezar</h2>
      <p>Los turnos, contratos y pagos se registran en la caja que tenga abierta.</p>
    </div>
    <div class="picker-grid">
      @for (cash of cashes(); track cash.id) {
        <article class="picker-card" [class.is-busy]="!!cash.openSession || !cash.active">
          <h3>{{ cash.description }}</h3>
          @if (!cash.active) {
            <p-tag value="Inactiva" severity="secondary" />
          } @else if (cash.openSession; as s) {
            <p class="muted"><i class="pi pi-lock" aria-hidden="true"></i> En uso por {{ s.username }} desde {{ s.openedAt | appDate: 'HH:mm' }}</p>
          } @else {
            <p class="muted"><i class="pi pi-lock-open" aria-hidden="true"></i> Disponible</p>
          }
          <p-button label="Abrir caja" icon="pi pi-sign-in" fluid [disabled]="!!cash.openSession || !cash.active || busy()"
            [loading]="busy()" (onClick)="open.emit(cash)" />
        </article>
      } @empty {
        <p-message severity="warn" icon="pi pi-exclamation-triangle">
          No tiene cajas asignadas. Pida a un gestor o al administrador que lo asigne a una caja.
        </p-message>
      }
    </div>
  `,
  styles: `
    .picker-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(16rem, 1fr)); gap: 1rem; max-width: 52rem; margin: 0 auto; }
    .picker-card { display: grid; gap: .75rem; padding: 1.25rem; border: 1px solid var(--p-content-border-color);
      border-radius: var(--p-border-radius-xl); background: var(--p-content-background); }
    .picker-card h3 { margin: 0; font-size: 1.15rem; }
    .picker-card p { margin: 0; }
    .picker-card.is-busy { opacity: .75; }
  `,
})
export class CashPickerComponent {
  readonly cashes = input<Cash[]>([]);
  readonly busy = input(false);
  readonly open = output<Cash>();
}
