export interface CashUser {
  userId: number;
  username: string;
  names: string;
  lastnames: string;
}

/** Quién opera la caja en este momento. */
export interface CashSession {
  userId: number;
  username: string;
  openedAt: string;
}

export interface Cash {
  id: number;
  description: string;
  active: boolean;
  users: CashUser[];
  openSession: CashSession | null;
}

export interface SaveCashRequest {
  description: string;
  active: boolean;
}

/** Máximo de cajeros por caja (regla del enunciado; la API responde 409 si se supera). */
export const MAX_CASHIERS_PER_CASH = 2;
