import { provideHttpClient, withFetch } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { MatIconRegistry } from '@angular/material/icon';
import { provideRouter, withComponentInputBinding } from '@angular/router';

import { provideApiConfiguration } from './api/api-configuration';
import { routes } from './app.routes';

function iconFontNamedNotGuessedByMatIcon() {
  return provideAppInitializer(() => {
    inject(MatIconRegistry).setDefaultFontSetClass(
      'material-symbols-outlined',
      'mat-ligature-font',
    );
  });
}

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes, withComponentInputBinding()),
    provideHttpClient(withFetch()),
    provideApiConfiguration(''),
    iconFontNamedNotGuessedByMatIcon(),
  ],
};
