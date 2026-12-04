import { SelectOption, TagSeverity } from '../../../shared/models/shared.models';

/** TurnResponse de la API. El código XX9999 lo genera sp_generate_turn_code. */
export interface Turn {
  id: number;
  code: string;
  date: string;
  cashId: number;
  cash: string;
  attentionTypeId: string;
  attentionType: string;
  status: string;
  statusDescription: string;
  gestorUserId: number;
  gestorUsername: string;
  attendedBy: number | null;
  attendedByUsername: string | null;
  attendedAt: string | null;
}

export interface TurnQuery {
  page: number;
  pageSize: number;
  date: string;
  cashId?: number | null;
  status?: string | null;
  attentionType?: string | null;
}

export const TurnStatus = { Pending: 'PEN', Called: 'LLA', Attended: 'ATE', Cancelled: 'ANU' } as const;

export const TURN_STATUS_OPTIONS: SelectOption[] = [
  { label: 'Pendiente', value: 'PEN' },
  { label: 'Llamado', value: 'LLA' },
  { label: 'Atendido', value: 'ATE' },
  { label: 'Anulado', value: 'ANU' },
];

export function turnStatusSeverity(status: string): TagSeverity {
  switch (status) {
    case 'PEN': return 'warn';
    case 'LLA': return 'info';
    case 'ATE': return 'success';
    default: return 'secondary';
  }
}
