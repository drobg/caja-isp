import { Component, inject } from '@angular/core';
import { NgModule } from '@angular/core';
import { ActivatedRoute, RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';

/**
 * Pantalla provisional para las opciones de menú cuyo módulo se construye en la fase 07.
 * La ruta ya está protegida por rol (roleGuard) igual que lo estará el módulo definitivo.
 */
@Component({
  selector: 'app-coming-soon',
  standalone: false,
  template: `
    <section class="page">
      <div class="empty-state">
        <i class="pi pi-cog" aria-hidden="true"></i>
        <h1>{{ title }}</h1>
        <p>Esta sección estará disponible próximamente.</p>
        <p-button label="Volver al inicio" icon="pi pi-home" routerLink="/home" />
      </div>
    </section>
  `,
})
export class ComingSoonComponent {
  readonly title = (inject(ActivatedRoute).snapshot.data['section'] as string | undefined) ?? 'En construcción';
}

const routes: Routes = [{ path: '', component: ComingSoonComponent }];

@NgModule({
  declarations: [ComingSoonComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class ComingSoonModule {}
