import { Component, inject } from '@angular/core';
import { LoadingService } from './core/services/loading.service';

/** Raíz: avisos (toast), diálogo de confirmación global e indicador de carga de las peticiones HTTP. */
@Component({
  selector: 'app-root',
  standalone: false,
  template: `
    @if (loading()) {
      <p-progressbar mode="indeterminate" styleClass="global-loading" aria-label="Cargando" />
    }
    <p-toast position="top-right" />
    <p-confirmdialog [style]="{ width: 'min(28rem, 95vw)' }" />
    <router-outlet />
  `,
})
export class AppComponent {
  readonly loading = inject(LoadingService).isLoading;
}
