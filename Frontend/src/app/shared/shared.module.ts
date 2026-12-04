import { NgModule } from '@angular/core';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AvatarModule } from '@openng/optimus-ui/avatar';
import { BadgeModule } from '@openng/optimus-ui/badge';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CardModule } from '@openng/optimus-ui/card';
import { ChartModule } from '@openng/optimus-ui/chart';
import { ConfirmDialogModule } from '@openng/optimus-ui/confirmdialog';
import { DatePickerModule } from '@openng/optimus-ui/datepicker';
import { DialogModule } from '@openng/optimus-ui/dialog';
import { DividerModule } from '@openng/optimus-ui/divider';
import { FileUploadModule } from '@openng/optimus-ui/fileupload';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputIconModule } from '@openng/optimus-ui/inputicon';
import { InputNumberModule } from '@openng/optimus-ui/inputnumber';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MenuModule } from '@openng/optimus-ui/menu';
import { MessageModule } from '@openng/optimus-ui/message';
import { PasswordModule } from '@openng/optimus-ui/password';
import { ProgressBarModule } from '@openng/optimus-ui/progressbar';
import { ProgressSpinnerModule } from '@openng/optimus-ui/progressspinner';
import { RippleModule } from '@openng/optimus-ui/ripple';
import { SelectModule } from '@openng/optimus-ui/select';
import { SelectButtonModule } from '@openng/optimus-ui/selectbutton';
import { SkeletonModule } from '@openng/optimus-ui/skeleton';
import { TableModule } from '@openng/optimus-ui/table';
import { TagModule } from '@openng/optimus-ui/tag';
import { TextareaModule } from '@openng/optimus-ui/textarea';
import { ToastModule } from '@openng/optimus-ui/toast';
import { ToggleSwitchModule } from '@openng/optimus-ui/toggleswitch';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { ClientFormFieldsComponent } from './components/client-form-fields/client-form-fields.component';
import { MoneyInputDirective } from './directives/money-input.directive';
import { BulkUploadComponent } from './components/bulk-upload/bulk-upload.component';
import { AppDatePipe } from './pipes/app-date.pipe';
import { FieldErrorPipe } from './pipes/field-error.pipe';
import { MoneyPipe } from './pipes/money.pipe';

/** Componentes de Optimus UI usados en la app; los módulos de feature solo importan SharedModule. */
const OPTIMUS_MODULES = [
  AvatarModule,
  BadgeModule,
  ButtonModule,
  CardModule,
  ChartModule,
  ConfirmDialogModule,
  DatePickerModule,
  DialogModule,
  DividerModule,
  FileUploadModule,
  IconFieldModule,
  InputIconModule,
  InputNumberModule,
  InputTextModule,
  MenuModule,
  MessageModule,
  PasswordModule,
  ProgressBarModule,
  ProgressSpinnerModule,
  RippleModule,
  SelectModule,
  SelectButtonModule,
  SkeletonModule,
  TableModule,
  TagModule,
  TextareaModule,
  ToastModule,
  ToggleSwitchModule,
  TooltipModule,
];

const DECLARATIONS = [FieldErrorPipe, AppDatePipe, BulkUploadComponent, ClientFormFieldsComponent, MoneyInputDirective, MoneyPipe];

@NgModule({
  declarations: DECLARATIONS,
  imports: [FormsModule, ReactiveFormsModule, RouterModule, ...OPTIMUS_MODULES],
  exports: [FormsModule, ReactiveFormsModule, RouterModule, ...OPTIMUS_MODULES, ...DECLARATIONS],
})
export class SharedModule {}
