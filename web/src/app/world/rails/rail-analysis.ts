import {
  computed,
  inject,
  linkedSignal,
  resource,
  ResourceRef,
  Signal,
  signal,
  WritableSignal,
} from '@angular/core';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { railDesignListing } from './rail-design-listing';
import { Blocks } from './track-looks';

/** What the analysis works out about a snapshot's rails, as the map and the 3D view both read it. */
export interface RailAnalysis {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designRisks: ResourceRef<RailDesignRisksResponse | undefined>;
  readonly blocks: Signal<Blocks>;
  readonly trainsFailed: Signal<string | null>;
  readonly designRisksFailed: Signal<string | null>;
  /** The signals in error of the listed rail design risks: an unused network's only while `showUnused` (BR-A26). */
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

export interface TrainChoice {
  readonly chosenTrain: WritableSignal<string | null>;
  /** Let go of whenever another train is chosen. */
  readonly pickedTrainRisk: WritableSignal<TrainRiskResponse | null>;
}

export function trainChoice(): TrainChoice {
  const chosenTrain = signal<string | null>(null);
  const pickedTrainRisk = linkedSignal<string | null, TrainRiskResponse | null>({
    source: chosenTrain,
    computation: () => null,
  });
  return { chosenTrain, pickedTrainRisk };
}
