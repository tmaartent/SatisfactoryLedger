import { computed, effect, ResourceRef, Signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { MapRails } from '../../api/models/map-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { loaded } from '../../shared/loaded';
import { MapView } from '../map/map-view';
import { layerToggle } from '../risks/layer-toggle';
import { railAnalysis } from './rail-analysis';
import { RailLayer } from './rail-layer';
import { RailRiskChoice, railRiskChoice } from './rail-risk-choice';
import { trackLooks } from './track-looks';
import { TrainReport } from './train-risk-details';

const CarsApartZoom = 3;

export interface RailsOnTheMap {
  readonly answer: ResourceRef<RailsResponse | undefined>;
  readonly designReport: Signal<RailDesignRisksResponse | undefined>;
  readonly designRisksFailed: Signal<string | null>;
  readonly trainReport: Signal<TrainReport | undefined>;
  readonly trainsFailed: Signal<string | null>;
  readonly holdsRails: Signal<boolean>;
  readonly railsNotRead: Signal<boolean>;
  readonly offersTabs: Signal<boolean>;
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
  const analysis = railAnalysis(params, shapes);
  const { answer, holdsRails } = analysis;
  const designReport = computed(() => loaded(analysis.designRisks));
  const looks = computed(() => trackLooks(shapes()?.tracks ?? [], analysis.blocks()));
  const trainReport = computed((): TrainReport | undefined => {
    const rails = loaded(answer);
    return (
      rails && {
        trains: rails.trains,
        riskKinds: rails.trainRiskKinds,
        notChecked: rails.trainRisksNotCheckedBecause,
        allTrains: rails.trains,
      }
    );
  });
  const choice = railRiskChoice({
    snapshot: params,
    designRisks: designReport,
    trainReport,
    openTab,
  });
  const shown = layerToggle(choice.lit);
  const signalErrors = analysis.signalErrors(choice.showUnusedDesignRisks);

  const draw = () =>
    layer.draw(shapes(), loaded(answer), looks(), shown(), choice.chosen(), signalErrors());
  const fitToChosenTrain = () => {
    const bounds = layer.routeBounds(
      untracked(() => shapes()),
      untracked(() => loaded(answer)),
      choice.chosen(),
    );
    if (bounds) view.highlight({ bounds, margin: 48, maxZoom: 1 });
  };
  const highlight = () => {
    const risk = choice.lit()?.place ?? null;
    const bounds = layer.highlight(shapes(), risk);
    if (bounds) view.highlight({ bounds, margin: 48, maxZoom: risk?.standing ? CarsApartZoom : 1 });
  };
  effect(draw);
  effect(highlight);
  effect(fitToChosenTrain);

  return {
    answer,
    designReport,
    designRisksFailed: analysis.designRisksFailed,
    trainReport,
    trainsFailed: analysis.trainsFailed,
    holdsRails,
    railsNotRead: analysis.railsNotRead,
    offersTabs: analysis.offersTabs,
    blocksLegend: computed(() => (holdsRails() ? looks().legend : null)),
    shown,
    showsPlatforms: computed(() => holdsRails() && shown()),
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
