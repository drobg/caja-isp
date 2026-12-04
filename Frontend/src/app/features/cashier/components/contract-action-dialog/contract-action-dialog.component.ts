import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { formatMoney } from '../../../../shared/utils/money';
import { IspService } from '../../../services/models/service.models';
import { Contract, ContractAction, Payment } from '../../models/cashier.models';
import { CashierService } from '../../services/cashier.service';

const TITLES: Record<ContractAction, string> = {
  payment: 'Registrar pago',
  service: 'Cambiar servicio',
  'payment-method': 'Cambiar forma de pago',
};

/**
 * Gestiones sobre un contrato vigente: pago (monto por defecto = precio del plan), cambio de servicio
 * (el actual pasa a SUS y se crea uno REN con la misma fecha de fin) y cambio de forma de pago.
 */
@Component({
  selector: 'app-contract-action-dialog',
  standalone: false,
  templateUrl: './contract-action-dialog.component.html',
})
export class ContractActionDialogComponent {
  private readonly service = inject(CashierService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly action = input<ContractAction>('payment');
  readonly contract = input<Contract | null>(null);
  readonly services = input<IspService[]>([]);
  readonly paymentMethods = input<CatalogItem[]>([]);
  readonly done = output<void>();

  readonly title = computed(() => TITLES[this.action()]);
  readonly saving = signal(false);
  readonly amount = signal<number | null>(null);
  readonly serviceId = signal<number | null>(null);
  readonly methodId = signal<number | null>(null);
  readonly history = signal<Payment[]>([]);

  readonly serviceOptions = computed(() =>
    this.services()
      .filter((s) => s.id !== this.contract()?.serviceId)
      .map((s) => ({ label: `${s.name} · ${s.speedMbps} Mbps · ${formatMoney(s.price)}`, value: s.id })),
  );
  readonly methodOptions = computed(() =>
    this.paymentMethods()
      .filter((m) => Number(m.id) !== this.contract()?.paymentMethodId)
      .map((m) => ({ label: m.description, value: Number(m.id) })),
  );
  readonly valid = computed(() => {
    switch (this.action()) {
      case 'payment': {
        const amount = this.amount();
        return amount !== null && amount > 0;
      }
      case 'service': return this.serviceId() !== null;
      default: return this.methodId() !== null;
    }
  });

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      const contract = this.contract();
      this.amount.set(contract?.price ?? null);
      this.serviceId.set(null);
      this.methodId.set(null);
      this.history.set([]);
      if (contract && this.action() === 'payment') {
        this.service.payments(contract.id).subscribe((payments) => this.history.set(payments));
      }
    });
  }

  save(): void {
    const contract = this.contract();
    if (!contract || !this.valid()) return;
    this.saving.set(true);
    const finish = (detail: string) => {
      this.saving.set(false);
      this.messages.add({ severity: 'success', summary: this.title(), detail, life: 6000 });
      this.done.emit();
      this.visible.set(false);
    };
    const fail = () => this.saving.set(false);

    switch (this.action()) {
      case 'payment':
        this.service.registerPayment(contract.id, this.amount()).subscribe({
          next: (p) => finish(`Pago de ${formatMoney(p.amount)} registrado para ${contract.serviceName}.`),
          error: fail,
        });
        break;
      case 'service':
        this.service.changeService(contract.id, this.serviceId()!).subscribe({
          next: (c) => finish(`Nuevo contrato ${c.serviceName} (renovación) hasta el ${c.endDate.slice(0, 10).split('-').reverse().join('/')}.`),
          error: fail,
        });
        break;
      case 'payment-method':
        this.service.changePaymentMethod(contract.id, this.methodId()!).subscribe({
          next: (c) => finish(`Forma de pago actualizada a ${c.paymentMethod}.`),
          error: fail,
        });
        break;
    }
  }
}
