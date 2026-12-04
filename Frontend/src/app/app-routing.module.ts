import { inject, NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/auth.guards';
import { Roles } from './core/models/auth.models';
import { AuthService } from './core/services/auth.service';
import { ForbiddenComponent } from './layout/forbidden/forbidden.component';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';
import { NotFoundComponent } from './layout/not-found/not-found.component';

const comingSoon = () => import('./features/coming-soon/coming-soon.module').then((m) => m.ComingSoonModule);

/**
 * Las rutas coinciden con las de la tabla menu (seed): /home, /dashboard, /users, /cashes, /turns,
 * /cashier, /clients, /services. Cada módulo de feature se carga de forma diferida y canMatch con
 * roleGuard impide descargar el de otro rol. Los módulos de la fase 07 reemplazan a ComingSoonModule.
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
        data: { roles: [Roles.Admin], section: 'Dashboard' },
        loadChildren: comingSoon,
      },
      {
        path: 'users',
        title: 'Usuarios | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin, Roles.Gestor], section: 'Usuarios' },
        loadChildren: comingSoon,
      },
      {
        path: 'cashes',
        title: 'Cajas | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin, Roles.Gestor], section: 'Cajas' },
        loadChildren: comingSoon,
      },
      {
        path: 'turns',
        title: 'Turnos | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Gestor], section: 'Turnos' },
        loadChildren: comingSoon,
      },
      {
        path: 'cashier',
        title: 'Procesos de caja | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Cajero], section: 'Procesos de caja' },
        loadChildren: comingSoon,
      },
      {
        path: 'clients',
        title: 'Clientes | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Cajero], section: 'Clientes' },
        loadChildren: comingSoon,
      },
      {
        path: 'services',
        title: 'Servicios | Caja ISP',
        canMatch: [roleGuard],
        data: { roles: [Roles.Admin], section: 'Servicios' },
        loadChildren: comingSoon,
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
