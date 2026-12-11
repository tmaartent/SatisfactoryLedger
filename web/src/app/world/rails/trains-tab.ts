import { Component, computed, input, linkedSignal, model } from '@angular/core';

import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { LegProblem } from '../../api/models/leg-problem';
import { StopResponse } from '../../api/models/stop-response';
import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskKindResponse } from '../../api/models/train-risk-kind-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainRiskSite } from '../../api/models/train-risk-site';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { trainColour } from './rail-layer';
import { trainName } from './train-name';
import { RouteFocus, RoutePart, RouteWindow, WindowSize, routeWindow } from './route-window';

const VehicleLengthMetres = 16;

const whyNotPredicted: Record<LegProblem, string> = {
  equalRoutes: 'two routes of equal length',
  noWay: 'no way there',
  noTrainStation: 'its train station is gone',
};
const PixelsPerMetre = 3;

const siteTitles: Record<TrainRiskSite, string> = {
  train: 'The train',
  station: 'Train station',
  blocks: 'Blocks',
  signal: 'Signal',
};

function firstRiskAlong(
  train: TrainResponse,
  titleOf: (risk: TrainRiskResponse) => string,
): RouteFocus | null {
  for (const track of train.legs.flatMap((leg) => leg.tracks)) {
    const risk = train.risks.find((risk) => risk.tracks.includes(track));
    if (risk) return { track, why: `the first risk: ${titleOf(risk)}` };
  }
  return null;
}

@Component({
  selector: 'app-trains-tab',
  templateUrl: './trains-tab.html',
  styleUrl: './trains-tab.scss',
})
export class TrainsTab {
  readonly trains = input.required<TrainResponse[]>();
  readonly tracks = input.required<TrackResponse[]>();
  readonly riskKinds = input<TrainRiskKindResponse[]>([]);
  readonly focus = input<RouteFocus | null>(null);
  readonly chosen = model<string | null>(null);
  readonly picked = model<TrainRiskResponse | null>(null);

  protected readonly shown = computed(
    () => this.trains().find((train) => train.id === this.chosen()) ?? null,
  );

  protected readonly notChecked = computed(
    () => this.riskKinds().find((kind) => !kind.checked)?.notCheckedBecause ?? null,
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

  protected readonly window = linkedSignal<
    { train: TrainResponse | null; tracks: TrackResponse[]; focus: RouteFocus | null },
    RouteWindow | null
  >({
    source: () => {
      const train = this.shown();
      return {
        train,
        tracks: this.tracks(),
        focus: this.focus() ?? (train ? firstRiskAlong(train, (risk) => this.titleOf(risk)) : null),
      };
    },
    computation: ({ train, tracks, focus }, previous) =>
      train
        ? routeWindow(
            train,
            tracks,
            focus,
            previous?.source.train?.id === train.id ? previous.value?.centre : undefined,
          )
        : null,
  });

  protected readonly windowSize = WindowSize;

  protected readonly round = Math.round;

  protected readonly vehicleWidth = VehicleLengthMetres * PixelsPerMetre;

  protected readonly trainColour = trainColour;

  protected readonly trainName = trainName;

  protected choose(train: TrainResponse): void {
    this.chosen.update((chosen) => (chosen === train.id ? null : train.id));
  }

  protected readonly whyNotPredicted = whyNotPredicted;

  private kindOf(risk: TrainRiskResponse): TrainRiskKindResponse | undefined {
    return this.riskKinds().find((kind) => kind.kind === risk.kind);
  }

  protected titleOf(risk: TrainRiskResponse): string {
    return this.kindOf(risk)?.title ?? risk.kind;
  }

  protected summaryOf(risk: TrainRiskResponse): string {
    return this.kindOf(risk)?.summary ?? '';
  }

  protected readonly cycleTracks = computed(
    () =>
      new Set(
        this.shownRisks()
          .filter((risk) => risk.kind === 'waitCycle')
          .flatMap((risk) => risk.tracks),
      ),
  );

  protected inCycle(part: RoutePart): boolean {
    return part.tracks.some((track) => this.cycleTracks().has(track));
  }

  protected trainNames(ids: string[]): string {
    return ids
      .map((id) => this.trains().find((train) => train.id === id))
      .map((train) => (train ? trainName(train.name) : 'a train no longer built'))
      .join(', ');
  }

  protected place(risk: TrainRiskResponse): string {
    const blocks = risk.numbers.find((number) => number.name === 'blocks')?.value;
    const site =
      risk.site === 'blocks' && blocks !== undefined ? `${blocks} blocks` : siteTitles[risk.site];
    if (!risk.position) return site;
    const at = (metres: number) => Math.round(metres).toLocaleString('en-US');
    return `${site} at ${at(risk.position.x)}, ${at(risk.position.y)}`;
  }

  protected numbersOf(risk: TrainRiskResponse): string {
    const text = (number: DesignRiskNumber) =>
      `${number.name}: ${number.value.toLocaleString('en-US', { maximumFractionDigits: 1 })} ${number.unit}`;
    return risk.numbers
      .filter((number) => number.unit !== 'pieces')
      .map((number) => ` · ${text(number)}`)
      .join('');
  }

  protected stopName(stop: StopResponse | null): string {
    return stop?.name ?? 'a stop no longer built';
  }

  protected label(vehicle: VehicleResponse): string {
    if (vehicle.kind === 'freightWagon') return 'F';
    return vehicle.facesBackwards ? 'L▶' : '◀L';
  }

  protected title(vehicle: VehicleResponse): string {
    if (vehicle.kind === 'freightWagon') return 'Freight wagon';
    return vehicle.facesBackwards ? 'Locomotive, facing backwards' : 'Locomotive, facing forwards';
  }
}
