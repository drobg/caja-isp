import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder } from '@angular/forms';
import { AuthService } from '../../../../core/services/auth.service';
import { AppValidators } from '../../../../shared/validators/app-validators';

/**
 * Solicita el correo de recuperación. La API responde igual exista o no el correo (no revela cuentas),
 * así que siempre se muestra el mismo mensaje de confirmación.
 */
@Component({
  selector: 'app-forgot-password',
  standalone: false,
  template: `
    <app-auth-shell title="Recuperar contraseña" subtitle="Le enviaremos un enlace para crear una nueva contraseña.">
      @if (sentMessage(); as message) {
        <p-message severity="success" icon="pi pi-envelope" styleClass="form-message">{{ message }}</p-message>
        <p class="hint">Revise su bandeja de entrada. El enlace vence en 30 minutos y solo se puede usar una vez.</p>
        <a routerLink="/login" class="link"><i class="pi pi-arrow-left"></i> Volver al inicio de sesión</a>
      } @else {
        <form [formGroup]="form" (ngSubmit)="submit()" class="form-stack" novalidate>
          <div class="field">
            <label for="email">Correo electrónico</label>
            <p-iconfield>
              <p-inputicon styleClass="pi pi-envelope" />
              <input
                pInputText
                id="email"
                type="email"
                formControlName="email"
                autocomplete="email"
                maxlength="120"
                autofocus
                fluid
                [invalid]="!!(form.controls.email | fieldError)"
              />
            </p-iconfield>
            @if (form.controls.email | fieldError; as message) {
              <small class="field-error" role="alert">{{ message }}</small>
            }
          </div>

          <p-button
            type="submit"
            label="Enviar enlace"
            icon="pi pi-send"
            [loading]="submitting()"
            [disabled]="form.invalid || submitting()"
            fluid
          />
          <a routerLink="/login" class="link link--center"><i class="pi pi-arrow-left"></i> Volver al inicio de sesión</a>
        </form>
      }
    </app-auth-shell>
  `,
})
export class ForgotPasswordComponent {
  private readonly auth = inject(AuthService);

  readonly form = inject(NonNullableFormBuilder).group({ email: ['', AppValidators.email] });
  readonly submitting = signal(false);
  readonly sentMessage = signal<string | null>(null);

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting.set(true);
    this.auth.forgotPassword({ email: this.form.getRawValue().email.trim() }).subscribe({
      next: (response) => this.sentMessage.set(response.message),
      // El interceptor muestra el error (p. ej. 503 si el servidor de correo no responde).
      error: () => this.submitting.set(false),
    });
  }
}
