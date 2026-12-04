import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable, map } from 'rxjs';
import { BulkImportResult } from '../models/shared.models';

/** Subida de archivos de carga masiva y descarga de plantillas (con el JWT del interceptor). */
@Service()
export class FileService {
  private readonly http = inject(HttpClient);

  upload(url: string, file: File): Observable<BulkImportResult> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.http.post<BulkImportResult>(url, form);
  }

  download(url: string, fileName: string): Observable<void> {
    return this.http.get(url, { responseType: 'blob' }).pipe(
      map((blob) => {
        const link = document.createElement('a');
        link.href = URL.createObjectURL(blob);
        link.download = fileName;
        link.click();
        setTimeout(() => URL.revokeObjectURL(link.href), 1000);
      }),
    );
  }
}
