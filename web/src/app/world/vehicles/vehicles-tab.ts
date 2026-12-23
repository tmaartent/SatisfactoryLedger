import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  input,
  model,
} from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehicleDetails } from './vehicle-details';
import { ListedVehicle, VehicleListing } from './vehicle-listing';

@Component({
  selector: 'app-vehicles-tab',
  imports: [MatIconModule, MatProgressBarModule],
  templateUrl: './vehicles-tab.html',
  styleUrl: './vehicles-tab.scss',
})
export class VehiclesTab {
  readonly listing = input.required<VehicleListing>();
  readonly details = input<VehicleDetails | null>(null);
  readonly chosen = model<string | null>(null);
  readonly picked = model<VehicleRiskResponse | null>(null);
  readonly placesRisks = input(false);
  readonly none = input('No vehicle drives by itself in this snapshot.');

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  protected choose(vehicle: ListedVehicle): void {
    this.chosen.update((chosen) => (chosen === vehicle.id ? null : vehicle.id));
    afterNextRender(
      () =>
        this.host.nativeElement
          .querySelector('section.vehicle-details')
          ?.scrollIntoView?.({ block: 'nearest' }),
      { injector: this.injector },
    );
  }

  protected names(routes: readonly { name: string }[]): string {
    return routes.map(({ name }) => name).join(', ');
  }

  protected detailsId(index: number): string {
    return `vehicle-details-${index}`;
  }
}
