/** Desfase fijo de Ecuador (UTC-5, sin horario de verano), igual que BusinessCalendar del backend. */
const ECUADOR_OFFSET_MS = -5 * 60 * 60 * 1000;

/** Hoy en Ecuador como Date local (a medianoche), para inicializar selectores de fecha. */
export function todayInEcuador(): Date {
  const ecuador = new Date(Date.now() + ECUADOR_OFFSET_MS);
  return new Date(ecuador.getUTCFullYear(), ecuador.getUTCMonth(), ecuador.getUTCDate());
}

/** Fecha del selector (local) → "yyyy-MM-dd" para los parámetros DateOnly de la API. */
export function toIsoDate(date: Date): string {
  const pad = (n: number) => n.toString().padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}
