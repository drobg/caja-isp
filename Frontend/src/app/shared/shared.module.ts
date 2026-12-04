import { NgModule } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AvatarModule } from '@openng/optimus-ui/avatar';
import { BadgeModule } from '@openng/optimus-ui/badge';
import { ButtonModule } from '@openng/optimus-ui/button';
import { CardModule } from '@openng/optimus-ui/card';
import { ConfirmDialogModule } from '@openng/optimus-ui/confirmdialog';
import { DialogModule } from '@openng/optimus-ui/dialog';
import { DividerModule } from '@openng/optimus-ui/divider';
import { IconFieldModule } from '@openng/optimus-ui/iconfield';
import { InputIconModule } from '@openng/optimus-ui/inputicon';
import { InputTextModule } from '@openng/optimus-ui/inputtext';
import { MenuModule } from '@openng/optimus-ui/menu';
import { MessageModule } from '@openng/optimus-ui/message';
import { PasswordModule } from '@openng/optimus-ui/password';
import { ProgressBarModule } from '@openng/optimus-ui/progressbar';
import { ProgressSpinnerModule } from '@openng/optimus-ui/progressspinner';
import { RippleModule } from '@openng/optimus-ui/ripple';
import { SelectModule } from '@openng/optimus-ui/select';
import { SkeletonModule } from '@openng/optimus-ui/skeleton';
import { TableModule } from '@openng/optimus-ui/table';
import { TagModule } from '@openng/optimus-ui/tag';
import { ToastModule } from '@openng/optimus-ui/toast';
import { TooltipModule } from '@openng/optimus-ui/tooltip';
import { AppDatePipe } from './pipes/app-date.pipe';
import { FieldErrorPipe } from './pipes/field-error.pipe';

/** Componentes de Optimus UI usados en la app; los módulos de feature solo importan SharedModule. */
const OPTIMUS_MODULES = [
  AvatarModule,
  BadgeModule,
  ButtonModule,
  CardModule,
  ConfirmDialogModule,
  DialogModule,
  DividerModule,
  IconFieldModule,
  InputIconModule,
  InputTextModule,
  MenuModule,
  MessageModule,
  PasswordModule,
  ProgressBarModule,
  ProgressSpinnerModule,
  RippleModule,
  SelectModule,
  SkeletonModule,
  TableModule,
  TagModule,
  ToastModule,
  TooltipModule,
];

const DECLARATIONS = [FieldErrorPipe, AppDatePipe];

@NgModule({
  declarations: DECLARATIONS,
  imports: [ReactiveFormsModule, RouterModule, ...OPTIMUS_MODULES],
  exports: [ReactiveFormsModule, RouterModule, ...OPTIMUS_MODULES, ...DECLARATIONS],
})
export class SharedModule {}
