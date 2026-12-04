import { CreateClientRequest } from '../../../shared/models/client.models';

/** ContractResponse de la API. */
export interface Contract {
  id: number;
  clientId: number;
  clientIdentification: string;
  clientName: string;
  serviceId: number;
  serviceName: string;
  speedMbps: number;
  price: number;
  devices: string[];
  status: string;
  statusDescription: string;
  paymentMethodId: number;
  paymentMethod: string;
  startDate: string;
  endDate: string;
}

export interface Payment {
  id: number;
  contractId: number;
  clientId: number;
  amount: number;
  paymentDate: string;
}

export interface CreateContractRequest {
  clientId: number | null;
  client: CreateClientRequest | null;
  serviceId: number;
  paymentMethodId: number;
  months: number;
}

/** Estados de contrato: VIG vigente, SUS sustituido, REN renovación de servicio, CAN cancelado. */
export const ContractStatus = { Active: 'VIG', Replaced: 'SUS', Renewed: 'REN', Cancelled: 'CAN' } as const;

/** Un contrato admite pagos y cambios mientras está vigente (VIG) o es la renovación vigente (REN). */
export const isOperable = (c: Contract) => c.status === ContractStatus.Active || c.status === ContractStatus.Renewed;

export function contractSeverity(status: string): 'success' | 'info' | 'secondary' | 'danger' {
  switch (status) {
    case 'VIG': return 'success';
    case 'REN': return 'info';
    case 'CAN': return 'danger';
    default: return 'secondary';
  }
}

export type ContractAction = 'payment' | 'service' | 'payment-method';

/** Qué gestión corresponde a cada tipo de atención del turno (prefijo del código). */
export const ATTENTION_HINTS: Record<string, { text: string; action?: ContractAction | 'cancel' | 'new' }> = {
  AC: { text: 'Atención al cliente: consulte sus datos o registre un contrato nuevo.', action: 'new' },
  PS: { text: 'Pago de servicio: registre el pago de un contrato vigente.', action: 'payment' },
  CS: { text: 'Cambio de servicio: el contrato actual pasa a sustituido y se crea uno nuevo con la misma fecha de fin.', action: 'service' },
  CF: { text: 'Cambio de forma de pago: actualice la forma de pago del contrato.', action: 'payment-method' },
  CC: { text: 'Cancelación de contrato: el contrato pasa a cancelado con fecha de fin de hoy.', action: 'cancel' },
};
