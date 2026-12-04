import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { AttentionPanelComponent } from './components/attention-panel/attention-panel.component';
import { CashPickerComponent } from './components/cash-picker/cash-picker.component';
import { ContractActionDialogComponent } from './components/contract-action-dialog/contract-action-dialog.component';
import { NewContractDialogComponent } from './components/new-contract-dialog/new-contract-dialog.component';
import { TurnQueueComponent } from './components/turn-queue/turn-queue.component';
import { CashierPageComponent } from './pages/cashier-page/cashier-page.component';

const routes: Routes = [{ path: '', component: CashierPageComponent }];

@NgModule({
  declarations: [
    CashierPageComponent,
    CashPickerComponent,
    TurnQueueComponent,
    AttentionPanelComponent,
    NewContractDialogComponent,
    ContractActionDialogComponent,
  ],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class CashierModule {}
