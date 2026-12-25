import { computed, inject, resource, ResourceRef, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { MapRails } from '../../api/models/map-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { listedRisks } from '../risks/design-listing';
import { kindOf } from '../risks/risk-kind';
import { Blocks } from './track-looks';

export const noRails: MapRails = { tracks: [], signals: [], stations: [], bufferStops: [] };

export interface RailAnalysis {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designRisks: ResourceRef<RailDesignRisksResponse | undefined>;
  readonly holdsRails: Signal<boolean>;
  readonly railsNotRead: Signal<boolean>;
  readonly offersTabs: Signal<boolean>;
  readonly blocks: Signal<Blocks>;
  readonly trainsFailed: Signal<string | null>;
  readonly designRisksFailed: Signal<string | null>;
  signalErrors(showUnused: Signal<boolean>): Signal<ReadonlyMap<string, readonly string[]>>;
}

export function railAnalysis(
  snapshot: () => { id: string } | undefined,
  shapes: () => MapRails | undefined,
): RailAnalysis {
  const api = inject(Api);
  const answer = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRails, params), abortSignal),
  });
  const designRisks = resource({
    params: snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRailDesignRisks, params), abortSignal),
  });
  const failed = (ref: ResourceRef<unknown>) =>
    computed(() => {
      const error = ref.error();
      return error ? problemMessage(error) : null;
    });
  const holdsRails = computed(() => {
    const { tracks, stations } = shapes() ?? noRails;
    return tracks.length > 0 || stations.length > 0;
  });
  const railsNotRead = computed(() => loaded(answer)?.holdsRails === false);
  return {
    answer,
    designRisks,
    holdsRails,
    railsNotRead,
    offersTabs: computed(() => holdsRails() || railsNotRead()),
    blocks: computed((): Blocks => {
      const error = answer.error();
      if (error) return { state: 'failed', reason: problemMessage(error) };
      const rails = loaded(answer);
      return rails ? { state: 'ready', tracks: rails.tracks } : { state: 'pending' };
    }),
    trainsFailed: failed(answer),
    designRisksFailed: failed(designRisks),
    signalErrors: (showUnused) =>
      computed(() => {
        const report = loaded(designRisks);
        const errors = new Map<string, string[]>();
        if (!report) return errors;
        for (const risk of listedRisks(report, showUnused())) {
          const title = kindOf(report.kinds, risk)?.title ?? risk.kind;
          for (const signal of risk.signalsInError)
            errors.set(signal, [...(errors.get(signal) ?? []), title]);
        }
        return errors;
      }),
  };
}
