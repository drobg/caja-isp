/**
 * La API se consume siempre por la ruta relativa /api:
 * - en desarrollo, `ng serve` la redirige a http://localhost:8080 (proxy.conf.json);
 * - en Docker, nginx hace proxy de /api al contenedor de la API.
 * Así el frontend no necesita CORS ni una URL distinta por entorno.
 */
export const environment = {
  apiUrl: '/api',
  /** Zona horaria de negocio (Ecuador, UTC-5 sin horario de verano), igual que el backend. */
  timezone: '-0500',
};
