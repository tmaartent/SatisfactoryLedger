import { Component, computed, input, model } from '@angular/core';

import { LegProblem } from '../../api/models/leg-problem';
import { StopResponse } from '../../api/models/stop-response';
import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { trainColour } from './rail-layer';
import { RouteFocus, WindowSize, routeWindow } from './route-window';

const VehicleLengthMetres = 16;

const whyNotPredicted: Record<LegProblem, string> = {
  equalRoutes: 'two routes of equal length',
  noWay: 'no way there',
  noTrainStation: 'its train station is gone',
};
const PixelsPerMetre = 3;

@Component({
  selector: 'app-trains-tab',
  templateUrl: './trains-tab.html',
  styleUrl: './trains-tab.scss',
})
export class TrainsTab {
  readonly trains = input.required<TrainResponse[]>();
  readonly tracks = input.required<TrackResponse[]>();
  readonly focus = input<RouteFocus | null>(null);
  readonly chosen = model<string | null>(null);

  protected readonly shown = computed(
    () => this.trains().find((train) => train.id === this.chosen()) ?? null,
  );

  protected readonly window = computed(() => {
    const train = this.shown();
    return train ? routeWindow(train, this.tracks(), this.focus()) : null;
  });

  protected readonly windowSize = WindowSize;

  protected readonly round = Math.round;

  protected readonly vehicleWidth = VehicleLengthMetres * PixelsPerMetre;

  protected readonly trainColour = trainColour;

  protected choose(train: TrainResponse): void {
    this.chosen.update((chosen) => (chosen === train.id ? null : train.id));
  }

  protected readonly whyNotPredicted = whyNotPredicted;

  protected stopName(stop: StopResponse | null): string {
    return stop?.name ?? 'a stop no longer built';
  }

  protected label(vehicle: VehicleResponse): string {
    if (vehicle.kind === 'freightWagon') return 'F';
    return vehicle.facesBackwards ? '◀L' : 'L▶';
  }

  protected title(vehicle: VehicleResponse): string {
    if (vehicle.kind === 'freightWagon') return 'Freight wagon';
    return vehicle.facesBackwards ? 'Locomotive, facing backwards' : 'Locomotive, facing forwards';
  }
}
