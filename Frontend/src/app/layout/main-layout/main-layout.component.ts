import { Component, computed, inject, signal } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { RoleLabels } from '../../core/models/auth.models';
import { AuthService } from '../../core/services/auth.service';
import { MenuService } from '../../core/services/menu.service';

/**
 * Plantilla de las páginas autenticadas: barra superior (usuario, caja, cerrar sesión) y menú lateral
 * construido con GET /api/menu (tablas menu + rol_menu: cada rol ve solo sus opciones).
 */
@Component({
  selector: 'app-main-layout',
  standalone: false,
  templateUrl: './main-layout.component.html',
  styleUrl: './main-layout.component.scss',
})
export class MainLayoutComponent {
  private readonly auth = inject(AuthService);
  private readonly menuService = inject(MenuService);

  readonly user = this.auth.user;
  readonly menu = this.menuService.items;
  readonly menuFailed = signal(false);
  readonly sidebarOpen = signal(false);
  readonly loggingOut = signal(false);
  readonly roleLabel = computed(() => RoleLabels[this.user()?.role ?? ''] ?? '');
  readonly initials = computed(() => {
    const u = this.user();
    return u ? `${u.names.charAt(0)}${u.lastnames.charAt(0)}`.toUpperCase() : '';
  });

  constructor() {
    this.loadMenu();
    // En pantallas pequeñas el menú se cierra al navegar.
    inject(Router)
      .events.pipe(filter((e) => e instanceof NavigationEnd))
      .subscribe(() => this.sidebarOpen.set(false));
  }

  loadMenu(): void {
    this.menuFailed.set(false);
    this.menuService.load().subscribe({ error: () => this.menuFailed.set(true) });
  }

  toggleSidebar(): void {
    this.sidebarOpen.update((open) => !open);
  }

  logout(): void {
    this.loggingOut.set(true);
    this.auth.logout().subscribe({ error: () => undefined });
  }
}
