import { computed, linkedSignal, WritableSignal } from '@angular/core';

import { Risk } from './design-listing';

export function layerToggle(lit: () => { readonly risk: Risk } | null): WritableSignal<boolean> {
  return linkedSignal<Risk | undefined, boolean>({
    source: computed(() => lit()?.risk),
    computation: (risk, before) => risk !== undefined || (before?.value ?? true),
  });
}
