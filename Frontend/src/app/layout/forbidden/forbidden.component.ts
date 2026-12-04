import { Component } from '@angular/core';

@Component({
  selector: 'app-forbidden',
  standalone: false,
  template: `
    <section class="page">
      <div class="empty-state">
        <i class="pi pi-lock" aria-hidden="true"></i>
        <h1>Acceso denegado</h1>
        <p>Su rol no tiene permisos para ver esta sección.</p>
        <p-button label="Volver al inicio" icon="pi pi-home" routerLink="/home" />
      </div>
    </section>
  `,
})
export class ForbiddenComponent {}
