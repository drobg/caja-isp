import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormControl, FormGroup } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { clientRequest, createClientForm } from '../../../../shared/forms/client-form';
import { Client } from '../../../../shared/models/client.models';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { formatMoney } from '../../../../shared/utils/money';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { IspService } from '../../../services/models/service.models';
import { Contract } from '../../models/cashier.models';
import { CashierService } from '../../services/cashier.service';

/**
 * Nuevo contrato. Con un cliente ya registrado se usa su id; si no existe, se ingresan sus datos y la API
 * registra cliente y contrato en una sola operación.
 */
@Component({
  selector: 'app-new-contract-dialog',
  standalone: false,
  templateUrl: './new-contract-dialog.component.html',
})
export class NewContractDialogComponent {
  private readonly service = inject(CashierService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  /** Cliente existente; null = cliente nuevo. */
  readonly client = input<Client | null>(null);
  /** Identificación buscada sin resultado: se precarga en el formulario del cliente nuevo. */
  readonly identification = input('');
  readonly services = input<IspService[]>([]);
  readonly paymentMethods = input<CatalogItem[]>([]);
  readonly created = output<Contract>();

  readonly saving = signal(false);
  readonly clientForm = createClientForm();
  readonly form = new FormGroup({
    serviceId: new FormControl<number | null>(null, AppValidators.selected('Seleccione un servicio.')),
    paymentMethodId: new FormControl<number | null>(null, AppValidators.selected('Seleccione una forma de pago.')),
    months: new FormControl<number | null>(12, AppValidators.numberBetween(1, 36, 'La duración del contrato debe estar entre 1 y 36 meses.')),
  });

  readonly serviceOptions = computed(() =>
    this.services().map((s) => ({ label: `${s.name} · ${s.speedMbps} Mbps · ${formatMoney(s.price)}`, value: s.id })),
  );
  readonly methodOptions = computed(() => this.paymentMethods().map((m) => ({ label: m.description, value: Number(m.id) })));
  readonly selectedService = signal<IspService | null>(null);

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      this.form.reset({ serviceId: null, paymentMethodId: null, months: 12 });
      this.selectedService.set(null);
      this.clientForm.reset({
        names: '', lastnames: '', identification: this.identification(), email: '', phoneNumber: '', address: '', referenceAddress: '',
      });
    });
    this.form.controls.serviceId.valueChanges.subscribe((id) =>
      this.selectedService.set(this.services().find((s) => s.id === id) ?? null),
    );
  }

  get invalid(): boolean {
    return this.form.invalid || (!this.client() && this.clientForm.invalid);
  }

  save(): void {
    const client = this.client();
    if (this.invalid) {
      this.form.markAllAsTouched();
      if (!client) this.clientForm.markAllAsTouched();
      return;
    }
    const { serviceId, paymentMethodId, months } = this.form.getRawValue();
    this.saving.set(true);
    this.service
      .createContract({
        clientId: client?.id ?? null,
        client: client ? null : clientRequest(this.clientForm),
        serviceId: serviceId!,
        paymentMethodId: paymentMethodId!,
        months: months ?? 12,
      })
      .subscribe({
        next: (contract) => {
          this.saving.set(false);
          this.messages.add({
            severity: 'success',
            summary: 'Contrato registrado',
            detail: `${contract.serviceName} para ${contract.clientName}, vigente hasta el ${contract.endDate.slice(0, 10).split('-').reverse().join('/')}.`,
            life: 6000,
          });
          this.created.emit(contract);
          this.visible.set(false);
        },
        error: () => this.saving.set(false),
      });
  }
}
