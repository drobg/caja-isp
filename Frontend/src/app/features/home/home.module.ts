import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { SharedModule } from '../../shared/shared.module';
import { WelcomeComponent } from './pages/welcome/welcome.component';

const routes: Routes = [{ path: '', component: WelcomeComponent }];

@NgModule({
  declarations: [WelcomeComponent],
  imports: [SharedModule, RouterModule.forChild(routes)],
})
export class HomeModule {}
