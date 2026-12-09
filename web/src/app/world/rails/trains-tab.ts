import { Component, computed, input, model } from '@angular/core';

import { TrainResponse } from '../../api/models/train-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { trainColour } from './rail-layer';

const VehicleLengthMetres = 16;
const PixelsPerMetre = 3;

@Component({
  selector: 'app-trains-tab',
  templateUrl: './trains-tab.html',
  styleUrl: './trains-tab.scss',
})
export class TrainsTab {
  readonly trains = input.required<TrainResponse[]>();
  readonly chosen = model<string | null>(null);

  protected readonly shown = computed(
    () => this.trains().find((train) => train.id === this.chosen()) ?? null,
  );

  protected readonly vehicleWidth = VehicleLengthMetres * PixelsPerMetre;

  protected readonly trainColour = trainColour;

  protected choose(train: TrainResponse): void {
    this.chosen.update((chosen) => (chosen === train.id ? null : train.id));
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
