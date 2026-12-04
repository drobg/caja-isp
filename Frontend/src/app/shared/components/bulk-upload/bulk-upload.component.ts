import { Component, inject, input, model, output, signal } from '@angular/core';
import { MessageService } from '@openng/optimus-ui/api';
import { FileUpload } from '@openng/optimus-ui/fileupload';
import { FileUploadHandlerEvent } from '@openng/optimus-ui/types/fileupload';
import { BulkImportResult } from '../../models/shared.models';
import { FileService } from '../../services/file.service';

/**
 * Diálogo de carga masiva (.xlsx o .csv). El backend valida fila por fila con las mismas reglas del
 * alta individual y devuelve { total, inserted, errors[{row, message}] }, que se muestra aquí.
 */
@Component({
  selector: 'app-bulk-upload',
  standalone: false,
  templateUrl: './bulk-upload.component.html',
  styleUrl: './bulk-upload.component.scss',
})
export class BulkUploadComponent {
  private readonly files = inject(FileService);
  private readonly messages = inject(MessageService);

  readonly visible = model(false);
  readonly header = input('Carga masiva');
  readonly uploadUrl = input.required<string>();
  readonly templateUrl = input<string>();
  readonly templateFileName = input('plantilla.csv');
  /** Columnas esperadas (se muestran como ayuda). */
  readonly columns = input<string[]>([]);
  readonly imported = output<BulkImportResult>();

  readonly maxFileSize = 5 * 1024 * 1024;
  readonly uploading = signal(false);
  readonly result = signal<BulkImportResult | null>(null);

  upload(event: FileUploadHandlerEvent, uploader: FileUpload): void {
    const file = event.files[0];
    if (!file) return;
    this.uploading.set(true);
    this.result.set(null);
    this.files.upload(this.uploadUrl(), file).subscribe({
      next: (result) => {
        this.uploading.set(false);
        this.result.set(result);
        uploader.clear();
        const severity = result.errors.length === 0 ? 'success' : result.inserted > 0 ? 'warn' : 'error';
        this.messages.add({
          severity,
          summary: 'Carga masiva procesada',
          detail: `${result.inserted} de ${result.total} filas insertadas.`,
          life: 5000,
        });
        if (result.inserted > 0) this.imported.emit(result);
      },
      error: () => {
        this.uploading.set(false);
        uploader.clear();
      },
    });
  }

  downloadTemplate(): void {
    const url = this.templateUrl();
    if (url) this.files.download(url, this.templateFileName()).subscribe();
  }

  onHide(): void {
    this.result.set(null);
  }
}
