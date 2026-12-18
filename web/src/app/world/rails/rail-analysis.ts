import { computed, inject, resource, ResourceRef, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { railDesignListing } from './rail-design-listing';
import { Blocks } from './track-looks';

export interface RailAnalysis {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designRisks: ResourceRef<RailDesignRisksResponse | undefined>;
  readonly blocks: Signal<Blocks>;
  readonly trainsFailed: Signal<string | null>;
  readonly designRisksFailed: Signal<string | null>;
  signalsInError(showUnused: Signal<boolean>): Signal<ReadonlySet<string>>;
}

export function railAnalysis(snapshot: () => { id: string } | undefined): RailAnalysis {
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
  return {
    answer,
    designRisks,
    blocks: computed((): Blocks => {
      const error = answer.error();
      if (error) return { state: 'failed', reason: problemMessage(error) };
      const rails = loaded(answer);
      return rails ? { state: 'ready', tracks: rails.tracks } : { state: 'pending' };
    }),
    trainsFailed: failed(answer),
    designRisksFailed: failed(designRisks),
    signalsInError: (showUnused) =>
      computed(() => {
        const report = loaded(designRisks);
        const unused = showUnused();
        return new Set(
          report
            ? railDesignListing(report, unused).listed.flatMap((risk) => risk.signalsInError)
            : [],
        );
      }),
  };
}
