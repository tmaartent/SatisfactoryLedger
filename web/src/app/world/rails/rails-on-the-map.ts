import { computed, effect, ResourceRef, Signal, signal, untracked, WritableSignal } from '@angular/core';
import * as L from 'leaflet';

import { MapRails } from '../../api/models/map-rails';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { loaded } from '../../shared/loaded';
import { linkTo, SeeIn3dLink } from '../area/see-in-3d';
import { railAnalysis, trainChoice } from './rail-analysis';
import { railDesignChoice } from './rail-design-listing';
import { PickedRisk, RailLayer } from './rail-layer';
import { trackLooks } from './track-looks';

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
  /** The area in 3D around the picked rail design risk, with it chosen there. */
  readonly designRiskIn3d: Signal<SeeIn3dLink | null>;
  /** The area in 3D around the picked train risk, with it chosen there under the chosen train. */
  readonly trainRiskIn3d: Signal<SeeIn3dLink | null>;
  attach(map: L.Map): void;
}

export function railsOnTheMap(
  params: () => { id: string } | undefined,
  shapes: () => MapRails | undefined,
  openTab: () => string | undefined,
  fitVisible: FitVisible,
): RailsOnTheMap {
  const layer = new RailLayer();
  const analysis = railAnalysis(params);
  const { answer, designRisks } = analysis;
  const holdsRails = computed(
    () => loaded(answer)?.holdsRails ?? ((shapes()?.tracks.length ?? 0) > 0 ? true : undefined),
  );
  const looks = computed(() => trackLooks(shapes()?.tracks ?? [], analysis.blocks()));
  const shown = signal(true);
  const { chosenTrain, pickedTrainRisk } = trainChoice();
  const designChoice = railDesignChoice(() => loaded(designRisks));
  const signalsInError = analysis.signalsInError(designChoice.showUnused);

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
        ? designChoice.picked()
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
    pickedDesignRisk: designChoice.picked,
    showUnusedDesignRisks: designChoice.showUnused,
    designRiskIn3d: computed(() => {
      const [risk, snapshot] = [designChoice.picked(), params()?.id];
      return risk && snapshot ? linkTo({ snapshot, railDesignRisk: risk }) : null;
    }),
    trainRiskIn3d: computed(() => {
      const [risk, train, snapshot] = [pickedTrainRisk(), chosenTrain(), params()?.id];
      return risk && train && snapshot ? linkTo({ snapshot, trainRisk: risk, train }) : null;
    }),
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
