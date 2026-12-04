import { Component, computed, inject, signal } from '@angular/core';
import { AuthService } from '../../../../core/services/auth.service';
import { RoleLabels } from '../../../../core/models/auth.models';
import { WelcomeResponse } from '../../models/welcome.models';
import { WelcomeService } from '../../services/welcome.service';

/**
 * Bienvenida: datos del usuario, turnos atendidos hoy (según el rol, calculado por la función
 * fn_turns_attended_today) y, para ADMIN/GESTOR, los usuarios pendientes de aprobación.
 */
@Component({
  selector: 'app-welcome',
  standalone: false,
  templateUrl: './welcome.component.html',
  styleUrl: './welcome.component.scss',
})
export class WelcomeComponent {
  private readonly service = inject(WelcomeService);
  private readonly auth = inject(AuthService);

  readonly data = signal<WelcomeResponse | null>(null);
  readonly failed = signal(false);
  readonly user = computed(() => this.data()?.user ?? this.auth.user());
  readonly roleLabel = computed(() => RoleLabels[this.user()?.role ?? ''] ?? '');
  readonly isAdmin = computed(() => this.user()?.role === 'ADMIN');

  constructor() {
    this.load();
  }

  load(): void {
    this.failed.set(false);
    this.service.get().subscribe({
      next: (response) => {
        this.data.set(response);
        this.auth.updateUser(response.user);
      },
      error: () => this.failed.set(true),
    });
  }
}
