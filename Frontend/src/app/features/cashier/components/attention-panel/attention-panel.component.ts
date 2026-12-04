import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { FormControl } from '@angular/forms';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { errorMessage } from '../../../../core/utils/problem-details';
import { clientRequest, createClientForm } from '../../../../shared/forms/client-form';
import { Client } from '../../../../shared/models/client.models';
import { CatalogItem } from '../../../../shared/models/shared.models';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { ClientsService } from '../../../clients/services/clients.service';
import { IspService } from '../../../services/models/service.models';
import { Turn } from '../../../turns/models/turn.models';
import { ATTENTION_HINTS, Contract, ContractAction, contractSeverity, isOperable } from '../../models/cashier.models';
import { CashierService } from '../../services/cashier.service';

/**
 * Atención del turno llamado: busca al cliente por identificación (o lo registra), muestra sus contratos y
 * permite contratar, pagar, cambiar servicio o forma de pago y cancelar. "Finalizar atención" registra la
 * atención del turno con el cliente atendido.
 */
@Component({
  selector: 'app-attention-panel',
  standalone: false,
  templateUrl: './attention-panel.component.html',
  styleUrl: './attention-panel.component.scss',
})
export class AttentionPanelComponent {
  private readonly cashier = inject(CashierService);
  private readonly clients = inject(ClientsService);
  private readonly messages = inject(MessageService);
  private readonly confirm = inject(ConfirmationService);

  readonly turn = input<Turn | null>(null);
  readonly services = input<IspService[]>([]);
  readonly paymentMethods = input<CatalogItem[]>([]);
  readonly attended = output<Turn>();
  readonly cancelTurn = output<Turn>();

  readonly identification = new FormControl('', { nonNullable: true, validators: AppValidators.identification });
  readonly searching = signal(false);
  readonly notFound = signal(false);
  readonly client = signal<Client | null>(null);
  readonly contracts = signal<Contract[]>([]);
  readonly finishing = signal(false);

  readonly hint = computed(() => {
    const turn = this.turn();
    return turn ? ATTENTION_HINTS[turn.attentionTypeId] ?? null : null;
  });
  readonly operable = computed(() => this.contracts().filter(isOperable));
  readonly history = computed(() => this.contracts().filter((c) => !isOperable(c)));
  readonly severity = contractSeverity;

  // diálogos
  readonly newContractVisible = signal(false);
  readonly actionVisible = signal(false);
  readonly action = signal<ContractAction>('payment');
  readonly selectedContract = signal<Contract | null>(null);
  readonly registerVisible = signal(false);
  readonly registering = signal(false);
  readonly clientForm = createClientForm();

  /**
   * Id del turno en atención. El refresco de la cola entrega objetos nuevos aunque el turno sea el mismo;
   * al depender solo del id (valor primitivo), el panel se reinicia únicamente cuando cambia el turno.
   */
  private readonly turnId = computed(() => this.turn()?.id ?? null);

  constructor() {
    // Turno distinto → atención nueva (cliente, contratos y búsqueda limpios).
    effect(() => {
      this.turnId();
      untracked(() => this.reset());
    });
  }

  reset(): void {
    this.identification.reset('');
    this.client.set(null);
    this.contracts.set([]);
    this.notFound.set(false);
  }

  search(): void {
    if (this.identification.invalid) {
      this.identification.markAsTouched();
      return;
    }
    const identification = this.identification.value.trim();
    this.searching.set(true);
    this.notFound.set(false);
    this.client.set(null);
    this.contracts.set([]);
    this.clients.getByIdentification(identification).subscribe({
      next: (client) => {
        this.searching.set(false);
        this.selectClient(client);
      },
      error: (err: unknown) => {
        this.searching.set(false);
        if (err instanceof HttpErrorResponse && err.status === 404) this.notFound.set(true);
        else this.messages.add({ severity: 'error', summary: 'Error', detail: errorMessage(err) });
      },
    });
  }

  selectClient(client: Client): void {
    this.client.set(client);
    this.notFound.set(false);
    this.loadContracts();
  }

  loadContracts(): void {
    const client = this.client();
    if (client) this.cashier.clientContracts(client.id).subscribe((contracts) => this.contracts.set(contracts));
  }

  // ---- registro de cliente (sin contrato) ----
  openRegister(): void {
    this.clientForm.reset({
      names: '', lastnames: '', identification: this.identification.value.trim(), email: '', phoneNumber: '', address: '', referenceAddress: '',
    });
    this.registerVisible.set(true);
  }

  register(): void {
    if (this.clientForm.invalid) {
      this.clientForm.markAllAsTouched();
      return;
    }
    this.registering.set(true);
    this.clients.create(clientRequest(this.clientForm)).subscribe({
      next: (client) => {
        this.registering.set(false);
        this.registerVisible.set(false);
        this.messages.add({ severity: 'success', summary: 'Cliente registrado', detail: `${client.names} ${client.lastnames}.` });
        this.identification.setValue(client.identification);
        this.selectClient(client);
      },
      error: () => this.registering.set(false),
    });
  }

  // ---- contratos ----
  onContractCreated(contract: Contract): void {
    const client = this.client();
    if (client) {
      this.loadContracts();
      return;
    }
    // Cliente nuevo registrado junto con el contrato: se carga para poder finalizar la atención.
    this.identification.setValue(contract.clientIdentification);
    this.clients.getByIdentification(contract.clientIdentification).subscribe((c) => this.selectClient(c));
  }

  openAction(contract: Contract, action: ContractAction): void {
    this.selectedContract.set(contract);
    this.action.set(action);
    this.actionVisible.set(true);
  }

  cancelContract(contract: Contract): void {
    this.confirm.confirm({
      header: 'Cancelar contrato',
      message: `¿Cancelar el contrato de ${contract.serviceName}? Su fecha de fin pasa a hoy y no admite más pagos ni cambios.`,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Cancelar contrato',
      rejectLabel: 'Volver',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', text: true },
      accept: () =>
        this.cashier.cancelContract(contract.id).subscribe(() => {
          this.messages.add({ severity: 'success', summary: 'Contrato cancelado', detail: `${contract.serviceName} de ${contract.clientName}.` });
          this.loadContracts();
        }),
    });
  }

  // ---- turno ----
  finish(): void {
    const turn = this.turn();
    const client = this.client();
    if (!turn || !client) return;
    this.finishing.set(true);
    this.cashier.attendTurn(turn.id, client.id).subscribe({
      next: (attended) => {
        this.finishing.set(false);
        this.messages.add({ severity: 'success', summary: `Turno ${attended.code} atendido`, detail: `Cliente ${client.names} ${client.lastnames}.` });
        this.attended.emit(attended);
      },
      error: () => this.finishing.set(false),
    });
  }

  fmtDate(iso: string): string {
    return iso.slice(0, 10).split('-').reverse().join('/');
  }
}
