import { SelectOption, TagSeverity } from '../../../shared/models/shared.models';

/** UserResponse de la API (correo e identificación ya descifrados). */
export interface User {
  id: number;
  username: string;
  names: string;
  lastnames: string;
  email: string;
  identification: string;
  role: string;
  status: string;
  statusDescription: string;
  isSessionActive: boolean;
  failedAttempts: number;
  lastLogin: string | null;
  createdAt: string;
  createdBy: number | null;
  createdByUsername: string | null;
  approvedBy: number | null;
  approvedByUsername: string | null;
  approvedAt: string | null;
}

export interface UserQuery {
  page: number;
  pageSize: number;
  search?: string | null;
  status?: string | null;
  role?: string | null;
}

export interface CreateUserRequest {
  username: string;
  password: string;
  names: string;
  lastnames: string;
  email: string;
  identification: string;
  role: string;
}

export type UpdateUserRequest = Omit<CreateUserRequest, 'username' | 'password'>;

export const UserStatus = { Active: 'ACT', Inactive: 'INA', Blocked: 'BLO', Pending: 'PEN' } as const;

export const USER_STATUS_OPTIONS: SelectOption[] = [
  { label: 'Activo', value: 'ACT' },
  { label: 'Inactivo', value: 'INA' },
  { label: 'Bloqueado', value: 'BLO' },
  { label: 'Pendiente', value: 'PEN' },
];

/** Roles que se gestionan desde la app (los ADMIN no se crean por la API). */
export const MANAGED_ROLE_OPTIONS: SelectOption[] = [
  { label: 'Gestor', value: 'GESTOR' },
  { label: 'Cajero', value: 'CAJERO' },
];

export const USER_BULK_COLUMNS = ['username', 'password', 'names', 'lastnames', 'email', 'identification', 'role'];

export function userStatusSeverity(status: string): TagSeverity {
  switch (status) {
    case 'ACT': return 'success';
    case 'PEN': return 'warn';
    case 'BLO': return 'danger';
    default: return 'secondary';
  }
}
