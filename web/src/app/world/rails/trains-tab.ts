import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  model,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

import { LegProblem } from '../../api/models/leg-problem';
import { StopResponse } from '../../api/models/stop-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { CarResponse } from '../../api/models/car-response';
import { TrainRiskKind } from '../../api/models/train-risk-kind';
import { TrainRiskOrder } from '../../api/models/train-risk-order';
import { numberText } from '../risk-number';
import { SeeIn3dLink } from '../area/see-in-3d';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { RiskKind, kindOf } from '../risks/risk-kind';
import { routeColours } from '../route-colours';
import { trainRiskPlace } from './train-risk-details';
import { trainName } from './train-name';

const CarLengthMetres = 16;

const whyNotPredicted: Record<LegProblem, string> = {
  equalRoutes: 'two routes of equal length',
  noWay: 'no way there',
  noTrainStation: 'its train station is gone',
};
const PixelsPerMetre = 3;

@Component({
  selector: 'app-trains-tab',
  imports: [KindsNotChecked, MatButtonModule, RouterLink],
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
  readonly seeIn3d = input<SeeIn3dLink | null>(null);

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

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  protected choose(train: TrainResponse): void {
    this.chosen.update((chosen) => (chosen === train.id ? null : train.id));
    afterNextRender(
      () =>
        this.host.nativeElement
          .querySelector('[aria-expanded="true"]')
          ?.scrollIntoView?.({ block: 'nearest' }),
      { injector: this.injector },
    );
  }

  protected readonly whyNotPredicted = whyNotPredicted;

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
