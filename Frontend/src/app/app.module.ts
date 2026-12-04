import { registerLocaleData } from '@angular/common';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import localeEsEc from '@angular/common/locales/es-EC';
import { LOCALE_ID, NgModule, provideBrowserGlobalErrorListeners } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { ConfirmationService, MessageService } from '@openng/optimus-ui/api';
import { provideOptimus } from '@openng/optimus-ui/config';
import { es } from '@openng/optimus-ui-locale/js/es.js';
import Aura from '@openng/optimus-ui-themes/aura';
import { AppRoutingModule } from './app-routing.module';
import { AppComponent } from './app.component';
import { authInterceptor, errorInterceptor, loadingInterceptor } from './core/interceptors/http.interceptors';
import { ForbiddenComponent } from './layout/forbidden/forbidden.component';
import { MainLayoutComponent } from './layout/main-layout/main-layout.component';
import { NotFoundComponent } from './layout/not-found/not-found.component';
import { SharedModule } from './shared/shared.module';

registerLocaleData(localeEsEc);

@NgModule({
  // El layout se carga de entrada (lo usan todas las páginas privadas); las features son lazy.
  declarations: [AppComponent, MainLayoutComponent, NotFoundComponent, ForbiddenComponent],
  imports: [BrowserModule, AppRoutingModule, SharedModule],
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([authInterceptor, loadingInterceptor, errorInterceptor])),
    provideOptimus({
      theme: { preset: Aura, options: { darkModeSelector: '.app-dark' } },
      translation: es,
      ripple: true,
    }),
    { provide: LOCALE_ID, useValue: 'es-EC' },
    MessageService,
    ConfirmationService,
  ],
  bootstrap: [AppComponent],
})
export class AppModule {}
