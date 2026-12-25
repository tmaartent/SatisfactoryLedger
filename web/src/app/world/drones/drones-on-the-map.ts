import { computed, inject, resource, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getDrones } from '../../api/fn/world/get-drones';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { DroneListing, droneListing } from './drone-listing';

export interface DronesOnTheMap {
  readonly listing: Signal<DroneListing>;
}

export function dronesOnTheMap(snapshot: () => { id: string } | undefined): DronesOnTheMap {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getDrones, params), abortSignal),
  });
  return {
    listing: computed(() => {
      const error = answer.error();
      return droneListing(loaded(answer), error ? problemMessage(error) : null);
    }),
  };
}
