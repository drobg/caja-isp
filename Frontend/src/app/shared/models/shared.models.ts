/** Resultado de una carga masiva (POST .../bulk): mismas claves que BulkImportResult del backend. */
export interface BulkImportError {
  row: number;
  message: string;
}

export interface BulkImportResult {
  total: number;
  inserted: number;
  errors: BulkImportError[];
}

export interface CatalogItem {
  id: string;
  description: string;
}

export interface SelectOption<T = string> {
  label: string;
  value: T;
}

export type TagSeverity = 'success' | 'info' | 'warn' | 'danger' | 'secondary' | 'contrast';
