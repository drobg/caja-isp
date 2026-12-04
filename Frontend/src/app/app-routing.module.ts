import { inject, NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/auth.guards';
import { Roles } from './core/models/auth.models';
import { AuthService } from './core/services/auth.service';
import { ForbiddenComponent } from './layout/forbidden/forbidden.component';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';
import { NotFoundComponent } from './layout/not-found/not-found.component';

/**
 * Las rutas coinciden con las de la tabla menu (seed): /home, /dashboard, /users, /cashes, /turns,
 * /cashier, /clients, /services. Cada módulo de feature se carga de forma diferida y canMatch con
 * roleGuard impide descargar el de otro rol.
 */
const routes: Routes = [
  // Raíz: con sesión al inicio, sin sesión al login. Debe ir primero: la ruta vacía de AuthModule
  // también coincide con "/" y, sin hija que la atienda, dejaba la página en blanco.
  {
    path: '',
    pathMatch: 'full',
    redirectTo: () => (inject(AuthService).isAuthenticated() ? '/home' : '/login'),
  },
  // Públicas: login, forgot-password, reset-password (enlace del correo).
  { path: '', loadChildren: () => import('./features/auth/auth.module').then((m) => m.AuthModule) },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'home' },
      {
        path: 'home',
        title: 'Inicio | Caja ISP',
        loadChildren: () => import('./features/home/home.module').then((m) => m.HomeModule),
      },
      {
        path: 'dashboard',
        title: 'Dashboard | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin] },
        loadChildren: () => import('./features/dashboard/dashboard.module').then((m) => m.DashboardModule),
      },
      {
        path: 'users',
        title: 'Usuarios | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin, Roles.Gestor] },
        loadChildren: () => import('./features/users/users.module').then((m) => m.UsersModule),
      },
      {
        path: 'cashes',
        title: 'Cajas | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin, Roles.Gestor] },
        loadChildren: () => import('./features/cashes/cashes.module').then((m) => m.CashesModule),
      },
      {
        path: 'turns',
        title: 'Turnos | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Gestor] },
        loadChildren: () => import('./features/turns/turns.module').then((m) => m.TurnsModule),
      },
      {
        path: 'cashier',
        title: 'Procesos de caja | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Cajero] },
        loadChildren: () => import('./features/cashier/cashier.module').then((m) => m.CashierModule),
      },
      {
        path: 'clients',
        title: 'Clientes | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Cajero] },
        loadChildren: () => import('./features/clients/clients.module').then((m) => m.ClientsModule),
      },
      {
        path: 'services',
        title: 'Servicios | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin] },
        loadChildren: () => import('./features/services/services.module').then((m) => m.ServicesModule),
      },
      { path: 'forbidden', component: ForbiddenComponent, title: 'Acceso denegado | Caja ISP' },
    ],
  },
  { path: '**', component: NotFoundComponent, title: 'Página no encontrada | Caja ISP' },
];

@NgModule({
  imports: [RouterModule.forRoot(routes, { scrollPositionRestoration: 'top' })],
  exports: [RouterModule],
})
export class AppRoutingModule {}
