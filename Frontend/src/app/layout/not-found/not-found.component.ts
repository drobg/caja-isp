import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-not-found',
  standalone: false,
  template: `
    <main class="page page--center">
      <div class="empty-state">
        <i class="pi pi-compass" aria-hidden="true"></i>
        <h1>Página no encontrada</h1>
        <p>La dirección que intentó abrir no existe.</p>
        <p-button
          [label]="authenticated() ? 'Volver al inicio' : 'Ir al inicio de sesión'"
          icon="pi pi-home"
          [routerLink]="authenticated() ? '/home' : '/login'"
        />
      </div>
    </main>
  `,
})
export class NotFoundComponent {
  readonly authenticated = inject(AuthService).isAuthenticated;
}
