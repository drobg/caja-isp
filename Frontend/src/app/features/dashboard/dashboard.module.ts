import { DecimalPipe } from '@angular/common';
import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { RankingChartComponent } from './components/ranking-chart/ranking-chart.component';
import { DashboardPageComponent } from './pages/dashboard-page/dashboard-page.component';

const routes: Routes = [{ path: '', component: DashboardPageComponent }];

@NgModule({
  declarations: [DashboardPageComponent, RankingChartComponent],
  imports: [SharedModule, DecimalPipe, RouterModule.forChild(routes)],
})
export class DashboardModule {}
