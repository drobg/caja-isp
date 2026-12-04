import { Component, input } from '@angular/core';

/** Marco visual de las pantallas públicas (login y recuperación de contraseña). */
@Component({
  selector: 'app-auth-shell',
  standalone: false,
  template: `
    <main class="auth-shell">
      <section class="auth-shell__brand" aria-hidden="true">
        <div class="auth-shell__logo"><i class="pi pi-wifi"></i></div>
        <h2>Caja ISP</h2>
        <p>Gestión de caja, turnos y contratos de servicio de internet.</p>
        <ul>
          <li><i class="pi pi-ticket"></i> Turnos por tipo de atención</li>
          <li><i class="pi pi-wallet"></i> Pagos y contratos</li>
          <li><i class="pi pi-shield"></i> Acceso por rol</li>
        </ul>
      </section>
      <section class="auth-shell__panel">
        <div class="auth-shell__card">
          <header>
            <h1>{{ title() }}</h1>
            @if (subtitle()) {
              <p class="auth-shell__subtitle">{{ subtitle() }}</p>
            }
          </header>
          <ng-content />
        </div>
      </section>
    </main>
  `,
  styleUrl: './auth-shell.component.scss',
})
export class AuthShellComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
}
