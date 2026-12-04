import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { guestGuard } from '../../core/guards/auth.guards';
import { SharedModule } from '../../shared/shared.module';
import { AuthShellComponent } from './components/auth-shell/auth-shell.component';
import { ForgotPasswordComponent } from './pages/forgot-password/forgot-password.component';
import { LoginComponent } from './pages/login/login.component';
import { ResetPasswordComponent } from './pages/reset-password/reset-password.component';

/** Pantallas públicas. /reset-password es la ruta del enlace que envía el backend por correo. */
const routes: Routes = [
  { path: 'login', component: LoginComponent, canActivate: [guestGuard], title: 'Iniciar sesión | Caja ISP' },
  { path: 'forgot-password', component: ForgotPasswordComponent, canActivate: [guestGuard], title: 'Recuperar contraseña | Caja ISP' },
  { path: 'reset-password', component: ResetPasswordComponent, title: 'Nueva contraseña | Caja ISP' },
];

@NgModule({
  declarations: [AuthShellComponent, LoginComponent, ForgotPasswordComponent, ResetPasswordComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class AuthModule {}
