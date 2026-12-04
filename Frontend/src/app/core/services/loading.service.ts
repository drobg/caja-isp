import { computed, Service, signal } from '@angular/core';

/** Contador de peticiones HTTP en curso para el indicador de carga global. */
@Service()
export class LoadingService {
  private readonly pending = signal(0);

  readonly isLoading = computed(() => this.pending() > 0);

  start(): void {
    this.pending.update((n) => n + 1);
  }

  stop(): void {
    this.pending.update((n) => Math.max(0, n - 1));
  }
}
