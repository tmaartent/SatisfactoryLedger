import {
  computed,
  effect,
  ResourceRef,
  Signal,
  signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as L from 'leaflet';

import { MapRails } from '../../api/models/map-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { loaded } from '../../shared/loaded';
import { MapView } from '../map/map-view';
import { railAnalysis } from './rail-analysis';
import { RailLayer } from './rail-layer';
import { RailRiskChoice, railRiskChoice } from './rail-risk-choice';
import { trackLooks } from './track-looks';

const CarsApartZoom = 3;

export interface RailsOnTheMap {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designReport: Signal<RailDesignRisksResponse | undefined>;
  readonly designRisksFailed: Signal<string | null>;
  readonly holdsRails: Signal<boolean | undefined>;
  readonly blocksLegend: Signal<string | null>;
  readonly shown: WritableSignal<boolean>;
  readonly showsPlatforms: Signal<boolean>;
  readonly choice: RailRiskChoice;
  attach(map: L.Map): void;
}

export function railsOnTheMap(
  params: () => { id: string } | undefined,
  shapes: () => MapRails | undefined,
  openTab: () => string | undefined,
  view: Pick<MapView, 'highlight'>,
): RailsOnTheMap {
  const layer = new RailLayer();
  const analysis = railAnalysis(params);
  const { answer } = analysis;
  const designReport = computed(() => loaded(analysis.designRisks));
  const holdsRails = computed(
    () => loaded(answer)?.holdsRails ?? ((shapes()?.tracks.length ?? 0) > 0 ? true : undefined),
  );
  const looks = computed(() => trackLooks(shapes()?.tracks ?? [], analysis.blocks()));
  const shown = signal(true);
  const choice = railRiskChoice({
    snapshot: params,
    designRisks: designReport,
    trains: () => loaded(answer)?.trains,
    openTab,
  });
  const signalErrors = analysis.signalErrors(choice.showUnusedDesignRisks);

  const draw = () =>
    layer.draw(shapes(), loaded(answer), looks(), shown(), choice.chosen(), signalErrors());
  const fitToChosenTrain = () => {
    const bounds = layer.routeBounds(
      untracked(() => shapes()),
      untracked(() => loaded(answer)),
      choice.chosen(),
    );
    if (bounds) view.highlight(bounds, 48, 1);
  };
  const highlight = () => {
    const risk = choice.lit()?.place ?? null;
    const bounds = layer.highlight(shapes(), risk);
    if (bounds) view.highlight(bounds, 48, risk?.standing ? CarsApartZoom : 1);
  };
  effect(draw);
  effect(highlight);
  effect(fitToChosenTrain);

  return {
    answer,
    designReport,
    designRisksFailed: analysis.designRisksFailed,
    holdsRails,
    blocksLegend: computed(() => (holdsRails() ? looks().legend : null)),
    shown,
    showsPlatforms: computed(() => holdsRails() === true && shown()),
    choice,
    attach: (map) => {
      layer.attach(map);
      untracked(() => {
        draw();
        highlight();
      });
    },
  };
}
