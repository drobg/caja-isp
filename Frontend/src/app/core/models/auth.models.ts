/** Roles del sistema (coinciden con el claim role del JWT y con rol.rolname). */
export const Roles = {
  Admin: 'ADMIN',
  Gestor: 'GESTOR',
  Cajero: 'CAJERO',
} as const;

export type Role = (typeof Roles)[keyof typeof Roles];

export const RoleLabels: Record<string, string> = {
  ADMIN: 'Administrador',
  GESTOR: 'Gestor',
  CAJERO: 'Cajero',
};

export interface LoginRequest {
  username: string;
  password: string;
}

/** GET /api/auth/me — el token es JWE (claims cifradas), por eso los datos del usuario vienen aparte. */
export interface CurrentUser {
  id: number;
  username: string;
  names: string;
  lastnames: string;
  email: string;
  identification: string;
  role: Role;
  status: string;
  statusDescription: string;
  lastLogin: string | null;
  cashId: number | null;
  cashDescription: string | null;
}

export interface LoginResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  user: CurrentUser;
}

export interface ForgotPasswordRequest {
  email: string;
}

export interface ResetPasswordRequest {
  token: string;
  newPassword: string;
  confirmPassword: string;
}

export interface MessageResponse {
  message: string;
}
