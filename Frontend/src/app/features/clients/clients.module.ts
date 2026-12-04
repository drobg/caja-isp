import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { ClientDialogComponent } from './components/client-dialog/client-dialog.component';
import { ClientListComponent } from './pages/client-list/client-list.component';

const routes: Routes = [{ path: '', component: ClientListComponent }];

@NgModule({
  declarations: [ClientListComponent, ClientDialogComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class ClientsModule {}
