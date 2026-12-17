import {
  computed,
  effect,
  inject,
  linkedSignal,
  resource,
  ResourceRef,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { MapRails } from '../../api/models/map-rails';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { railDesignListing } from './rail-design-listing';
import { PickedRisk, RailLayer } from './rail-layer';
import { Blocks, trackLooks } from './track-looks';

const RailDesignTab = 'rail-design';
const TrainsTab = 'trains';
const CarsApartZoom = 3;

export type FitVisible = (bounds: L.LatLngBounds, margin: number, maxZoom?: number) => void;

export interface RailsOnTheMap {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designRisks: ResourceRef<RailDesignRisksResponse | undefined>;
  readonly holdsRails: Signal<boolean | undefined>;
  readonly blocksLegend: Signal<string | null>;
  readonly shown: WritableSignal<boolean>;
  readonly showsPlatforms: Signal<boolean>;
  readonly chosenTrain: WritableSignal<string | null>;
  readonly pickedTrainRisk: WritableSignal<TrainRiskResponse | null>;
  readonly pickedDesignRisk: WritableSignal<RailDesignRiskResponse | null>;
  readonly showUnusedDesignRisks: WritableSignal<boolean>;
  attach(map: L.Map): void;
}

export function railsOnTheMap(
  params: () => { id: string } | undefined,
  shapes: () => MapRails | undefined,
  openTab: () => string | undefined,
  fitVisible: FitVisible,
): RailsOnTheMap {
  const api = inject(Api);
  const layer = new RailLayer();
  const answer = resource({
    params,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRails, params), abortSignal),
  });
  const designRisks = resource({
    params,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRailDesignRisks, params), abortSignal),
  });
  const holdsRails = computed(
    () => loaded(answer)?.holdsRails ?? ((shapes()?.tracks.length ?? 0) > 0 ? true : undefined),
  );
  const blocks = computed((): Blocks => {
    const error = answer.error();
    if (error) return { state: 'failed', reason: problemMessage(error) };
    const rails = loaded(answer);
    return rails ? { state: 'ready', tracks: rails.tracks } : { state: 'pending' };
  });
  const looks = computed(() => trackLooks(shapes()?.tracks ?? [], blocks()));
  const shown = signal(true);
  const chosenTrain = signal<string | null>(null);
  const pickedTrainRisk = linkedSignal<string | null, TrainRiskResponse | null>({
    source: chosenTrain,
    computation: () => null,
  });
  const showUnusedDesignRisks = signal(false);
  const designListing = computed(() => {
    const report = loaded(designRisks);
    const showUnused = showUnusedDesignRisks();
    return {
      report,
      showUnused,
      listed: report ? railDesignListing(report, showUnused).listed : [],
    };
  });
  const pickedDesignRisk = linkedSignal<
    {
      report: RailDesignRisksResponse | undefined;
      showUnused: boolean;
      listed: RailDesignRiskResponse[];
    },
    RailDesignRiskResponse | null
  >({
    source: designListing,
    computation: (listing, previous) =>
      previous?.value &&
      previous.source.report === listing.report &&
      previous.source.showUnused !== listing.showUnused &&
      listing.listed.includes(previous.value)
        ? previous.value
        : null,
  });
  const signalsInError = computed(
    () => new Set(designListing().listed.flatMap((risk) => risk.signalsInError)),
  );

  const draw = () =>
    layer.draw(shapes(), loaded(answer), looks(), shown(), chosenTrain(), signalsInError());
  const fitToChosenTrain = () => {
    const bounds = layer.routeBounds(
      untracked(() => shapes()),
      untracked(() => loaded(answer)),
      chosenTrain(),
    );
    if (bounds) fitVisible(bounds, 48, 1);
  };
  const highlight = () => {
    const tab = openTab();
    const risk: PickedRisk | null =
      tab === RailDesignTab
        ? pickedDesignRisk()
        : tab === TrainsTab
          ? shownOfTrainRisk(pickedTrainRisk())
          : null;
    const bounds = layer.highlight(shapes(), risk);
    if (bounds) fitVisible(bounds, 48, risk?.standing ? CarsApartZoom : 1);
  };
  effect(draw);
  effect(highlight);
  effect(fitToChosenTrain);

  return {
    answer,
    designRisks,
    holdsRails,
    blocksLegend: computed(() => (holdsRails() ? looks().legend : null)),
    shown,
    showsPlatforms: computed(() => holdsRails() === true && shown()),
    chosenTrain,
    pickedTrainRisk,
    pickedDesignRisk,
    showUnusedDesignRisks,
    attach: (map) => {
      layer.attach(map);
      untracked(() => {
        draw();
        highlight();
      });
    },
  };
}

function shownOfTrainRisk(risk: TrainRiskResponse | null): PickedRisk | null {
  if (!risk) return null;
  return {
    tracks: risk.tracks,
    signals: risk.site === 'signal' ? [risk.sitsAt] : [],
    position: risk.position,
    standing: risk.standing ?? undefined,
  };
}
