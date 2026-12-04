import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { ServiceFormDialogComponent } from './components/service-form-dialog/service-form-dialog.component';
import { ServiceListComponent } from './pages/service-list/service-list.component';

const routes: Routes = [{ path: '', component: ServiceListComponent }];

@NgModule({
  declarations: [ServiceListComponent, ServiceFormDialogComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class ServicesModule {}
