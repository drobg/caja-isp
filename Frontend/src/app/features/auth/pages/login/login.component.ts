import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../../core/services/auth.service';
import { errorMessage } from '../../../../core/utils/problem-details';
import { AppValidators } from '../../../../shared/validators/app-validators';

/**
 * Inicio de sesión. Los datos se validan en el cliente (mismas reglas del backend) antes de llamar a la API;
 * el error de la API (401 credenciales, 403 pendiente/inactivo, 423 bloqueado) se muestra en el formulario.
 */
@Component({
  selector: 'app-login',
  standalone: false,
  templateUrl: './login.component.html',
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly form = inject(NonNullableFormBuilder).group({
    username: ['', AppValidators.username],
    password: ['', AppValidators.password],
  });

  readonly submitting = signal(false);
  readonly error = signal<{ message: string; locked: boolean } | null>(null);
  readonly sessionExpired = this.route.snapshot.queryParamMap.get('reason') === 'expired';

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.error.set(null);
    this.submitting.set(true);

    const { username, password } = this.form.getRawValue();
    this.auth.login({ username: username.trim(), password }).subscribe({
      next: () => void this.router.navigateByUrl(this.returnUrl()),
      error: (err: unknown) => {
        this.submitting.set(false);
        const status = err instanceof HttpErrorResponse ? err.status : 0;
        this.error.set({ message: errorMessage(err), locked: status === 423 });
        if (status === 401) this.form.controls.password.reset();
      },
    });
  }

  /** Solo rutas internas, para no redirigir a otro sitio con un returnUrl manipulado. */
  private returnUrl(): string {
    const url = this.route.snapshot.queryParamMap.get('returnUrl');
    return url && url.startsWith('/') && !url.startsWith('//') && !url.startsWith('/login') ? url : '/home';
  }
}
