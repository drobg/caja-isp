import { CurrentUser } from '../../../core/models/auth.models';

/** Usuario pendiente de aprobación (subconjunto de UserResponse de la API). */
export interface PendingUser {
  id: number;
  username: string;
  names: string;
  lastnames: string;
  role: string;
  statusDescription: string;
  createdAt: string;
  createdByUsername: string | null;
}

/** GET /api/dashboard/welcome */
export interface WelcomeResponse {
  user: CurrentUser;
  turnsAttendedToday: number;
  turnsAttendedScope: string;
  pendingApprovals: PendingUser[] | null;
}
