import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormControl, NonNullableFormBuilder } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { AuthService } from '../../../../core/services/auth.service';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { MANAGED_ROLE_OPTIONS, User } from '../../models/user.models';
import { UsersService } from '../../services/users.service';

/**
 * Alta y edición de usuarios GESTOR/CAJERO. Usuario y contraseña solo se ingresan al crear.
 * El ADMIN crea usuarios activos; el GESTOR los crea pendientes de aprobación del ADMIN.
 */
@Component({
  selector: 'app-user-form-dialog',
  standalone: false,
  templateUrl: './user-form-dialog.component.html',
})
export class UserFormDialogComponent {
  private readonly service = inject(UsersService);
  private readonly messages = inject(MessageService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly visible = model(false);
  /** null = nuevo usuario. */
  readonly user = input<User | null>(null);
  readonly saved = output<User>();

  readonly isGestor = inject(AuthService).hasRole('GESTOR');
  readonly isEdit = computed(() => this.user() !== null);
  readonly roleOptions = MANAGED_ROLE_OPTIONS;
  readonly saving = signal(false);

  readonly form = this.fb.group({
    username: ['', AppValidators.username],
    password: ['', AppValidators.password],
    names: ['', AppValidators.personName('Los nombres')],
    lastnames: ['', AppValidators.personName('Los apellidos')],
    email: ['', AppValidators.email],
    identification: ['', AppValidators.identification],
    role: new FormControl<string>('CAJERO', { nonNullable: true, validators: AppValidators.selected('El rol es obligatorio.') }),
  });

  constructor() {
    // Al abrir: carga el usuario a editar o limpia el formulario.
    effect(() => {
      if (!this.visible()) return;
      const user = this.user();
      this.form.reset({
        username: user?.username ?? '',
        password: '',
        names: user?.names ?? '',
        lastnames: user?.lastnames ?? '',
        email: user?.email ?? '',
        identification: user?.identification ?? '',
        role: user?.role ?? 'CAJERO',
      });
      const credentials = [this.form.controls.username, this.form.controls.password];
      credentials.forEach((control) => (user ? control.disable() : control.enable()));
    });
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const data = {
      names: value.names.trim(),
      lastnames: value.lastnames.trim(),
      email: value.email.trim(),
      identification: value.identification.trim(),
      role: value.role,
    };
    const user = this.user();
    const request$ = user
      ? this.service.update(user.id, data)
      : this.service.create({ ...data, username: value.username.trim(), password: value.password });

    this.saving.set(true);
    request$.subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.messages.add({
          severity: 'success',
          summary: user ? 'Usuario actualizado' : 'Usuario creado',
          detail:
            !user && saved.status === 'PEN'
              ? `${saved.username} quedó pendiente de aprobación del administrador.`
              : `${saved.username} se guardó correctamente.`,
          life: 5000,
        });
        this.saved.emit(saved);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
