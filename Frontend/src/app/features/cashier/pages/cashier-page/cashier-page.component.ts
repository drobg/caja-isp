import { Component, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { interval } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { Cash } from '../../../cashes/models/cash.models';
import { IspService } from '../../../services/models/service.models';
import { Turn, TurnStatus } from '../../../turns/models/turn.models';
import { CashierService } from '../../services/cashier.service';

/** Cada cuánto se refresca la cola en segundo plano mientras la caja está abierta. */
const QUEUE_REFRESH_MS = 20_000;

/**
 * Procesos de caja (solo CAJERO). Sin caja abierta muestra sus cajas para abrir una (solo un cajero
 * puede operar cada caja a la vez). Con caja abierta: cola de turnos, llamar, atender y gestionar contratos.
 */
@Component({
  selector: 'app-cashier-page',
  standalone: false,
  templateUrl: './cashier-page.component.html',
  styleUrl: './cashier-page.component.scss',
})
export class CashierPageComponent {
  private readonly service = inject(CashierService);
  private readonly auth = inject(AuthService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly user = this.auth.user;
  readonly openCashId = computed(() => this.user()?.cashId ?? null);
  readonly cashes = signal<Cash[] | null>(null);
  readonly openCash = computed(() => this.cashes()?.find((c) => c.id === this.openCashId()) ?? null);
  readonly queue = signal<Turn[]>([]);
  /**
   * Turno en atención. El refresco periódico reemplaza la lista de la cola, pero mientras sea el mismo
   * turno (mismo id y estado) se conserva la referencia anterior para no tocar el panel de atención.
   */
  readonly calledTurn = computed(() => this.queue().find((t) => t.status === TurnStatus.Called) ?? null, {
    equal: (a, b) => a?.id === b?.id && a?.status === b?.status,
  });
  readonly busy = signal(false);

  readonly services = signal<IspService[]>([]);
  readonly paymentMethods = signal<CatalogItem[]>([]);

  constructor() {
    this.loadCashes();
    this.service.services().subscribe((s) => this.services.set(s));
    this.service.paymentMethods().subscribe((m) => this.paymentMethods.set(m));

    // Con caja abierta se carga la cola; al cerrarla se vacía.
    effect(() => {
      if (this.openCashId()) this.loadQueue();
      else this.queue.set([]);
    });

    interval(QUEUE_REFRESH_MS)
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        if (this.openCashId()) this.loadQueue(true);
      });
  }

  loadCashes(): void {
    this.service.myCashes().subscribe({ next: (c) => this.cashes.set(c), error: () => this.cashes.set([]) });
  }

  loadQueue(background = false): void {
    this.service.queue(background).subscribe((turns) => this.queue.set(turns));
  }

  open(cash: Cash): void {
    this.busy.set(true);
    this.service.openCash(cash.id).subscribe({
      next: (response) => {
        this.auth.applyLoginResponse(response);
        this.busy.set(false);
        this.messages.add({ severity: 'success', summary: 'Caja abierta', detail: `Está operando ${cash.description}.` });
        this.loadCashes();
      },
      error: () => {
        this.busy.set(false);
        this.loadCashes();
      },
    });
  }

  close(): void {
    const cash = this.openCash();
    const cashId = this.openCashId();
    if (!cashId) return;
    const pendingCount = this.queue().length;
    this.confirm.confirm({
      header: 'Cerrar caja',
      message:
        pendingCount > 0
          ? `Quedan ${pendingCount} turnos en la cola. ¿Cerrar ${cash?.description ?? 'la caja'} de todos modos? Otro cajero asignado podrá abrirla.`
          : `¿Cerrar ${cash?.description ?? 'la caja'}? Otro cajero asignado podrá abrirla.`,
      icon: 'pi pi-power-off',
      acceptLabel: 'Cerrar caja',
      rejectLabel: 'Cancelar',
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.closeCash(cashId).subscribe((response) => {
          this.auth.applyLoginResponse(response);
          this.messages.add({ severity: 'success', summary: 'Caja cerrada', detail: `${cash?.description ?? 'La caja'} quedó libre.` });
          this.loadCashes();
        }),
    });
  }

  call(turn: Turn): void {
    this.service.callTurn(turn.id).subscribe((called) => {
      this.messages.add({ severity: 'info', summary: `Turno ${called.code}`, detail: `${called.attentionType}: llame al cliente.` });
      this.loadQueue();
    });
  }

  onAttended(): void {
    this.loadQueue();
  }

  cancelTurn(turn: Turn): void {
    this.confirm.confirm({
      header: 'Anular turno',
      message: `¿Anular el turno ${turn.code}? Úselo si el cliente no se presentó.`,
      icon: 'pi pi-ban',
      acceptLabel: 'Anular',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.service.cancelTurn(turn.id).subscribe((cancelled) => {
          this.messages.add({ severity: 'success', summary: 'Turno anulado', detail: `${cancelled.code} fue anulado.` });
          this.loadQueue();
        }),
    });
  }
}
