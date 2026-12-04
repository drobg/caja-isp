import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { TurnCreateDialogComponent } from './components/turn-create-dialog/turn-create-dialog.component';
import { TurnReassignDialogComponent } from './components/turn-reassign-dialog/turn-reassign-dialog.component';
import { TurnBoardComponent } from './pages/turn-board/turn-board.component';

const routes: Routes = [{ path: '', component: TurnBoardComponent }];

@NgModule({
  declarations: [TurnBoardComponent, TurnCreateDialogComponent, TurnReassignDialogComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class TurnsModule {}
