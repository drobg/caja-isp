import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MessageService } from '@openng/optimus-ui/api';
import { map } from 'rxjs';
import { AuthService } from '../../../../core/services/auth.service';
import { errorMessage } from '../../../../core/utils/problem-details';
import { AppValidators } from '../../../../shared/validators/app-validators';

/** Formato del token que genera la API: base64url (A–Z, a–z, 0–9, - y _) de 43 caracteres. */
const TOKEN_FORMAT = /^[A-Za-z0-9_-]{43}$/;

/** Nueva contraseña desde el enlace del correo (/reset-password?token=...). */
@Component({
  selector: 'app-reset-password',
  standalone: false,
  template: `
    <app-auth-shell title="Nueva contraseña" subtitle="Debe tener entre 8 y 30 caracteres, al menos un número y una mayúscula.">
      @if (!token()) {
        <p-message severity="error" icon="pi pi-times-circle" styleClass="form-message">
          El enlace de recuperación no es válido o está incompleto. Solicite uno nuevo.
        </p-message>
        <div class="form-stack">
          <p-button label="Solicitar un nuevo enlace" icon="pi pi-envelope" routerLink="/forgot-password" fluid />
          <a routerLink="/login" class="link link--center"><i class="pi pi-arrow-left"></i> Volver al inicio de sesión</a>
        </div>
      } @else {
        @if (error(); as message) {
          <p-message severity="error" icon="pi pi-times-circle" styleClass="form-message">
            {{ message }}
            <a routerLink="/forgot-password" class="message-link">Solicitar un nuevo enlace</a>
          </p-message>
        }
        <form [formGroup]="form" (ngSubmit)="submit()" class="form-stack" novalidate>
          <div class="field">
            <label for="newPassword">Nueva contraseña</label>
            <p-password
              inputId="newPassword"
              formControlName="newPassword"
              [toggleMask]="true"
              [feedback]="false"
              autocomplete="new-password"
              [maxlength]="30"
              fluid
              [invalid]="!!(form.controls.newPassword | fieldError)"
            />
            @if (form.controls.newPassword | fieldError; as message) {
              <small class="field-error" role="alert">{{ message }}</small>
            }
          </div>
          <div class="field">
            <label for="confirmPassword">Confirmar contraseña</label>
            <p-password
              inputId="confirmPassword"
              formControlName="confirmPassword"
              [toggleMask]="true"
              [feedback]="false"
              autocomplete="new-password"
              [maxlength]="30"
              fluid
              [invalid]="!!(form.controls.confirmPassword | fieldError)"
            />
            @if (form.controls.confirmPassword | fieldError; as message) {
              <small class="field-error" role="alert">{{ message }}</small>
            }
          </div>
          <p-button
            type="submit"
            label="Guardar contraseña"
            icon="pi pi-check"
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
export class ResetPasswordComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly messages = inject(MessageService);

  /**
   * Token del enlace del correo. Se lee de forma reactiva: si se navega a /reset-password sin token
   * estando ya en la página, Angular reutiliza el componente y el snapshot quedaría con el token anterior.
   * Vacío o con formato distinto al que genera la API (base64url de 32 bytes) → enlace no válido.
   */
  private readonly route = inject(ActivatedRoute);
  private readonly tokenParam = toSignal(this.route.queryParamMap.pipe(map((params) => params.get('token'))), {
    initialValue: this.route.snapshot.queryParamMap.get('token'),
  });
  readonly token = computed(() => {
    const value = (this.tokenParam() ?? '').trim();
    return TOKEN_FORMAT.test(value) ? value : null;
  });
  readonly form = inject(NonNullableFormBuilder).group(
    {
      newPassword: ['', AppValidators.password],
      confirmPassword: ['', AppValidators.required('Confirme la contraseña.')],
    },
    { validators: AppValidators.match('newPassword', 'confirmPassword') },
  );
  readonly submitting = signal(false);
  readonly error = signal<string | null>(null);

  submit(): void {
    const token = this.token();
    if (this.form.invalid || !token) {
      this.form.markAllAsTouched();
      return;
    }
    this.error.set(null);
    this.submitting.set(true);
    this.auth.resetPassword({ token, ...this.form.getRawValue() }).subscribe({
      next: (response) => {
        this.messages.add({ severity: 'success', summary: 'Contraseña actualizada', detail: response.message, life: 6000 });
        void this.router.navigate(['/login']);
      },
      error: (err: unknown) => {
        this.submitting.set(false);
        this.error.set(errorMessage(err));
      },
    });
  }
}
