import {
  computed,
  effect,
  linkedSignal,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { linkTo, RailChoice, SeeIn3dLink } from '../area/see-in-3d';
import { railDesignChoice } from './rail-design-listing';

export const RailDesignTabKey = 'rail-design';
export const TrainsTabKey = 'trains';

export interface LitPlace {
  readonly tracks: string[];
  readonly signals: string[];
  readonly position: TrackPosition | null;
  readonly standing: TrainStandingResponse | null;
}

export type LitRailRisk = { readonly place: LitPlace } & (
  | { readonly tab: typeof RailDesignTabKey; readonly risk: RailDesignRiskResponse }
  | { readonly tab: typeof TrainsTabKey; readonly risk: TrainRiskResponse }
);

export interface RailRiskChoice {
  readonly showUnusedDesignRisks: WritableSignal<boolean>;
  readonly pickedDesignRisk: WritableSignal<RailDesignRiskResponse | null>;
  readonly chosenTrain: WritableSignal<string | null>;
  readonly pickedTrainRisk: WritableSignal<TrainRiskResponse | null>;
  readonly lit: Signal<LitRailRisk | null>;
  readonly designRiskIn3d: Signal<SeeIn3dLink | null>;
  readonly trainRiskIn3d: Signal<SeeIn3dLink | null>;
  choose(requested: RailChoice): void;
}

export interface RailRiskChoiceView {
  snapshot: () => { id: string } | undefined;
  designRisks: () => RailDesignRisksResponse | undefined;
  trains: () => TrainResponse[] | undefined;
  openTab: () => string | undefined;
}

export function railRiskChoice(view: RailRiskChoiceView): RailRiskChoice {
  const designChoice = railDesignChoice(view.designRisks);
  const chosenTrain = signal<string | null>(null);
  const pickedTrainRisk = linkedSignal<string | null, TrainRiskResponse | null>({
    source: chosenTrain,
    computation: () => null,
  });

  const requested = signal<RailChoice | null>(null);
  effect(() => {
    const choice = requested();
    if (!choice) return;
    const names = (risk: RailDesignRiskResponse | TrainRiskResponse) =>
      risk.kind === choice.kind && risk.sitsAt === choice.sitsAt;
    if (choice.tab === RailDesignTabKey) {
      const report = view.designRisks();
      if (!report) return;
      const risk = report.risks.find(names) ?? null;
      untracked(() => {
        if (risk?.unused) designChoice.showUnused.set(true);
        designChoice.picked.set(risk);
      });
    } else {
      const trains = view.trains();
      if (!trains) return;
      const holding = trains.filter((train) => train.risks.some(names));
      const train = holding.find((train) => train.id === choice.train) ?? holding.at(0);
      untracked(() => {
        chosenTrain.set(train?.id ?? null);
        pickedTrainRisk.set(train?.risks.find(names) ?? null);
      });
    }
    requested.set(null);
  });

  return {
    showUnusedDesignRisks: designChoice.showUnused,
    pickedDesignRisk: designChoice.picked,
    chosenTrain,
    pickedTrainRisk,
    lit: computed((): LitRailRisk | null => {
      const tab = view.openTab();
      if (tab === RailDesignTabKey) {
        const risk = designChoice.picked();
        return (
          risk && {
            tab,
            risk,
            place: {
              tracks: risk.tracks,
              signals: risk.signals,
              position: risk.position,
              standing: null,
            },
          }
        );
      }
      const risk = tab === TrainsTabKey ? pickedTrainRisk() : null;
      return (
        risk && {
          tab: TrainsTabKey,
          risk,
          place: {
            tracks: risk.tracks,
            signals: risk.site === 'signal' ? [risk.sitsAt] : [],
            position: risk.position,
            standing: risk.standing,
          },
        }
      );
    }),
    designRiskIn3d: computed(() => {
      const [risk, snapshot] = [designChoice.picked(), view.snapshot()?.id];
      return risk && snapshot ? linkTo({ snapshot, railDesignRisk: risk }) : null;
    }),
    trainRiskIn3d: computed(() => {
      const [risk, train, snapshot] = [pickedTrainRisk(), chosenTrain(), view.snapshot()?.id];
      return risk && train && snapshot ? linkTo({ snapshot, trainRisk: risk, train }) : null;
    }),
    choose: (choice) => requested.set(choice),
  };
}
