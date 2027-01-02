import { computed, inject, Signal } from '@angular/core';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { MapRails } from '../../api/models/map-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { followedAnswer } from '../../shared/followed-answer';
import { listedRisks } from '../risks/design-listing';
import { kindOf } from '../risks/risk-kind';
import { Rails, railsOf } from './rails';
import { Blocks } from './track-looks';

export const noRails: MapRails = { tracks: [], signals: [], stations: [], bufferStops: [] };

export interface RailAnalysis {
  readonly rails: Signal<Rails | undefined>;
  readonly designRisks: Signal<RailDesignRisksResponse | undefined>;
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
  const answer = followedAnswer({
    params: snapshot,
    ask: (params) => api.invoke$Response(getRails, params),
  });
  const designRisks = followedAnswer({
    params: snapshot,
    ask: (params) => api.invoke$Response(getRailDesignRisks, params),
  });
  const rails = computed(() => {
    const latest = answer.latest();
    return latest && railsOf(latest);
  });
  const holdsRails = computed(() => {
    const { tracks, stations } = shapes() ?? noRails;
    return tracks.length > 0 || stations.length > 0;
  });
  const railsNotRead = computed(() => answer.latest()?.holdsRails === false);
  return {
    rails,
    designRisks: designRisks.latest,
    holdsRails,
    railsNotRead,
    offersTabs: computed(() => holdsRails() || railsNotRead()),
    blocks: computed((): Blocks => {
      const reason = answer.failed();
      if (reason !== null) return { state: 'failed', reason };
      const read = rails();
      return read ? { state: 'ready', tracks: read.tracks } : { state: 'pending' };
    }),
    trainsFailed: answer.failed,
    designRisksFailed: designRisks.failed,
    signalErrors: (showUnused) =>
      computed(() => {
        const report = designRisks.latest();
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
