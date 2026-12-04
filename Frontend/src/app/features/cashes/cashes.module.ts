import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { AssignCashierDialogComponent } from './components/assign-cashier-dialog/assign-cashier-dialog.component';
import { CashFormDialogComponent } from './components/cash-form-dialog/cash-form-dialog.component';
import { CashListComponent } from './pages/cash-list/cash-list.component';

const routes: Routes = [{ path: '', component: CashListComponent }];

@NgModule({
  declarations: [CashListComponent, CashFormDialogComponent, AssignCashierDialogComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class CashesModule {}
