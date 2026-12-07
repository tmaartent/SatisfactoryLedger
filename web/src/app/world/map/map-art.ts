import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, resource } from '@angular/core';

import { Api } from '../../api/api';
import { getMapArt } from '../../api/fn/catalog/get-map-art';

@Injectable({ providedIn: 'root' })
export class MapArt {
  private readonly api = inject(Api);

  readonly art = resource({
    loader: async () => {
      try {
        return await this.api.invoke(getMapArt);
      } catch (error) {
        if (error instanceof HttpErrorResponse && error.status === 404) return null;
        throw error;
      }
    },
  });
}
