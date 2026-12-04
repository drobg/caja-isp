import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormArray, FormControl, NonNullableFormBuilder } from '@angular/forms';
import { MessageService } from '@openng/optimus-ui/api';
import { AppValidators } from '../../../../shared/validators/app-validators';
import { IspService } from '../../models/service.models';
import { IspServicesService } from '../../services/isp-services.service';

const deviceValidator = AppValidators.requiredMax('El nombre del equipo es obligatorio.', 50, 'El nombre del equipo no puede superar 50 caracteres.');

/** Alta y edición de un servicio con su lista de equipos (mismas reglas que SaveServiceRequestValidator). */
@Component({
  selector: 'app-service-form-dialog',
  standalone: false,
  templateUrl: './service-form-dialog.component.html',
})
export class ServiceFormDialogComponent {
  private readonly service = inject(IspServicesService);
  private readonly messages = inject(MessageService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly visible = model(false);
  readonly item = input<IspService | null>(null);
  readonly saved = output<IspService>();
  readonly isEdit = computed(() => this.item() !== null);
  readonly saving = signal(false);

  readonly form = this.fb.group({
    name: ['', AppValidators.requiredMax('El nombre del servicio es obligatorio.', 100, 'El nombre del servicio no puede superar 100 caracteres.')],
    description: ['', AppValidators.requiredMax('La descripción del servicio es obligatoria.', 150, 'La descripción del servicio no puede superar 150 caracteres.')],
    speedMbps: new FormControl<number | null>(null, AppValidators.numberBetween(1, 100_000, 'La velocidad debe estar entre 1 y 100000 Mbps.')),
    price: new FormControl<number | null>(null, AppValidators.numberBetween(0.01, 99_999_999.99, 'El precio debe ser mayor a 0.')),
    devices: this.fb.array<FormControl<string>>([], {
      validators: (array) => ((array as FormArray).length === 0 ? { required: 'El servicio debe incluir al menos un equipo.' } : null),
    }),
  });

  get devices(): FormArray<FormControl<string>> {
    return this.form.controls.devices;
  }

  constructor() {
    effect(() => {
      if (!this.visible()) return;
      const item = this.item();
      this.devices.clear();
      (item?.devices.length ? item.devices : ['']).forEach((d) => this.addDevice(d));
      this.form.reset({
        name: item?.name ?? '',
        description: item?.description ?? '',
        speedMbps: item?.speedMbps ?? null,
        price: item?.price ?? null,
        devices: item?.devices.length ? item.devices : [''],
      });
    });
  }

  addDevice(value = ''): void {
    this.devices.push(this.fb.control(value, deviceValidator));
  }

  removeDevice(index: number): void {
    this.devices.removeAt(index);
    this.devices.markAsTouched();
  }

  save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const value = this.form.getRawValue();
    const request = {
      name: value.name.trim(),
      description: value.description.trim(),
      speedMbps: value.speedMbps ?? 0,
      price: value.price ?? 0,
      devices: value.devices.map((d) => d.trim()),
    };
    const item = this.item();
    this.saving.set(true);
    (item ? this.service.update(item.id, request) : this.service.create(request)).subscribe({
      next: (saved) => {
        this.saving.set(false);
        this.messages.add({ severity: 'success', summary: item ? 'Servicio actualizado' : 'Servicio creado', detail: `${saved.name} se guardó correctamente.` });
        this.saved.emit(saved);
        this.visible.set(false);
      },
      error: () => this.saving.set(false),
    });
  }
}
