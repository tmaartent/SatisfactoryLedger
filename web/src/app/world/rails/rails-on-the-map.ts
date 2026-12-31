import { computed, ResourceRef, Signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { MapRails } from '../../api/models/map-rails';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { loaded } from '../../shared/loaded';
import { fadePanes } from '../map/fading';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { Strength } from '../map/layers-by-tab';
import { MapView, ViewAsked } from '../map/map-view';
import { layerToggle } from '../risks/layer-toggle';
import { railAnalysis } from './rail-analysis';
import { RailLayer, RailPanes } from './rail-layer';
import { RailRiskChoice, railRiskChoice } from './rail-risk-choice';
import { Rails } from './rails';
import { trackLooks } from './track-looks';
import { TrainReport } from './train-risk-details';

const CarsApartZoom = 3;

export interface RailsOnTheMap {
  readonly answer: ResourceRef<Rails | undefined>;
  readonly designReport: Signal<RailDesignRisksResponse | undefined>;
  readonly designRisksFailed: Signal<string | null>;
  readonly trainReport: Signal<TrainReport | undefined>;
  readonly trainsFailed: Signal<string | null>;
  readonly holdsRails: Signal<boolean>;
  readonly railsNotRead: Signal<boolean>;
  readonly offersTabs: Signal<boolean>;
  readonly blocksLegend: Signal<string | null>;
  readonly switchedOn: WritableSignal<boolean>;
  readonly showsPlatforms: Signal<boolean>;
  readonly choice: RailRiskChoice;
  attach(map: L.Map): void;
}

export function railsOnTheMap(
  params: () => { id: string } | undefined,
  shapes: () => MapRails | undefined,
  openTab: () => string | undefined,
  view: Pick<MapView, 'highlight'>,
  strength: () => Strength,
): RailsOnTheMap {
  const drawing = new RailLayer();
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
  const switchedOn = layerToggle(choice.lit);
  const isDrawn = computed(() => strength() !== 'hidden');
  const signalErrors = analysis.signalErrors(choice.showUnusedDesignRisks);

  const draw = () =>
    drawing.draw(
      shapes(),
      loaded(answer),
      looks(),
      isDrawn(),
      choice.chosenRoute(),
      signalErrors(),
    );
  const routeOfTheChosenTrain = (): ViewAsked | null => {
    choice.chosen();
    const bounds = drawing.routeBounds(
      untracked(() => shapes()),
      untracked(choice.chosenRoute),
    );
    return bounds && { bounds, margin: 48, maxZoom: 1 };
  };
  const litPlace = () => choice.lit()?.place ?? null;
  const placeOfTheLitRisk = (): ViewAsked | null => {
    const risk = litPlace();
    const bounds = drawing.boundsOfRisk(shapes(), risk);
    return bounds && { bounds, margin: 48, maxZoom: risk?.standing ? CarsApartZoom : 1 };
  };
  const layer = layerOnTheMap({
    add: (map) => drawing.attach(map),
    draws: [
      draw,
      (map) => fadePanes(map, RailPanes, strength()),
      () => drawing.drawRisk(shapes(), litPlace()),
    ],
    moves: { view, litRisk: placeOfTheLitRisk, chosen: routeOfTheChosenTrain },
  });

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
    switchedOn,
    showsPlatforms: computed(() => holdsRails() && strength() === 'shown'),
    choice,
    attach: layer.attach,
  };
}
