import { Component, computed, input, model } from '@angular/core';

import { LegProblem } from '../../api/models/leg-problem';
import { StopResponse } from '../../api/models/stop-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { CarResponse } from '../../api/models/car-response';
import { TrainRiskKind } from '../../api/models/train-risk-kind';
import { TrainRiskOrder } from '../../api/models/train-risk-order';
import { numberText } from '../risk-number';
import { rowInView } from '../row-in-view';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { RiskCount } from '../risks/risk-count';
import { RiskKind, kindOf } from '../risks/risk-kind';
import { risksFirst } from '../risks/risks-first';
import { routeColours } from '../route-colours';
import { trainRiskPlace } from './train-risk-details';
import { trainName } from './train-name';

const CarLengthMetres = 16;

const shownByItsRisk = null;

const whyNotPredicted: Record<LegProblem, string | typeof shownByItsRisk> = {
  equalRoutes: 'two routes of equal length',
  noWay: 'no way there',
  noTrainStation: 'its train station is gone',
  stationUnreachableWithSignals: shownByItsRisk,
  invalidLocomotivePlacement: shownByItsRisk,
};
const PixelsPerMetre = 3;

@Component({
  selector: 'app-trains-tab',
  imports: [KindsNotChecked, RiskCount],
  templateUrl: './trains-tab.html',
  styleUrl: './trains-tab.scss',
})
export class TrainsTab {
  readonly trains = input.required<TrainResponse[]>();
  readonly riskKinds = input<RiskKind<TrainRiskKind, TrainRiskOrder>[]>([]);
  readonly notChecked = input<string | null>(null);
  readonly allTrains = input<TrainResponse[] | null>(null);
  readonly chosen = model<string | null>(null);
  readonly picked = model<TrainRiskResponse | null>(null);

  protected readonly rows = computed(() => risksFirst(this.trains(), this.riskKinds()));

  protected readonly shown = computed(
    () => this.trains().find((train) => train.id === this.chosen()) ?? null,
  );

  protected readonly shownRisks = computed(() => {
    const train = this.shown();
    if (!train) return [];
    const order = this.riskKinds().map((kind) => kind.kind);
    const route = train.legs.flatMap((leg) => leg.tracks);
    const alongTheRoute = (risk: TrainRiskResponse) => {
      const at = route.findIndex((track) => risk.tracks.includes(track));
      return at < 0 ? route.length : at;
    };
    return [...train.risks].sort(
      (a, b) =>
        order.indexOf(a.kind) - order.indexOf(b.kind) || alongTheRoute(a) - alongTheRoute(b),
    );
  });

  protected readonly carWidth = CarLengthMetres * PixelsPerMetre;

  private readonly everyTrain = computed(() => this.allTrains() ?? this.trains());

  protected readonly colourOf = computed(() => routeColours(this.everyTrain()));

  protected readonly trainName = trainName;

  protected detailsId(index: number): string {
    return `train-details-${index}`;
  }

  private readonly showInView = rowInView({ row: ['[aria-expanded="true"]'] });

  protected choose(train: TrainResponse): void {
    this.chosen.update((chosen) => (chosen === train.id ? null : train.id));
    this.showInView();
  }

  protected readonly notPredicted = computed(() =>
    (this.shown()?.unpredictableLegs ?? []).flatMap(({ from, to, why }) => {
      const words = whyNotPredicted[why];
      return words === shownByItsRisk ? [] : [{ from, to, why: words }];
    }),
  );

  protected titleOf(risk: TrainRiskResponse): string {
    return kindOf(this.riskKinds(), risk)?.title ?? risk.kind;
  }

  protected summaryOf(risk: TrainRiskResponse): string {
    return kindOf(this.riskKinds(), risk)?.summary ?? '';
  }

  protected trainNames(ids: string[]): string {
    return ids
      .map((id) => this.everyTrain().find((train) => train.id === id))
      .map((train) => (train ? trainName(train.name) : 'a train no longer built'))
      .join(', ');
  }

  protected place(risk: TrainRiskResponse): string {
    return trainRiskPlace(risk);
  }

  protected numbersOf(risk: TrainRiskResponse): string {
    return risk.numbers.map((number) => ` · ${numberText(number)}`).join('');
  }

  protected stopName(stop: StopResponse | null): string {
    return stop?.name ?? 'a stop no longer built';
  }

  protected label(car: CarResponse): string {
    if (car.kind === 'freightWagon') return 'F';
    return car.facesBackwards ? 'L▶' : '◀L';
  }

  protected title(car: CarResponse): string {
    if (car.kind === 'freightWagon') return 'Freight wagon';
    return car.facesBackwards ? 'Locomotive, facing backwards' : 'Locomotive, facing forwards';
  }
}
