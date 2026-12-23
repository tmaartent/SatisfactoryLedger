import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  afterRenderEffect,
  inject,
  input,
  model,
} from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';

import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { SeeIn3dLink } from '../area/see-in-3d';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { SelectedOutside } from './vehicle-choice';
import { VehicleDetails } from './vehicle-details';
import { ListedVehicle, VehicleListing } from './vehicle-listing';

@Component({
  selector: 'app-vehicles-tab',
  imports: [KindsNotChecked, MatButtonModule, RouterLink, MatIconModule, MatProgressBarModule],
  templateUrl: './vehicles-tab.html',
  styleUrl: './vehicles-tab.scss',
})
export class VehiclesTab {
  readonly listing = input.required<VehicleListing>();
  readonly details = input<VehicleDetails | null>(null);
  readonly chosen = model<string | null>(null);
  readonly picked = model<VehicleRiskResponse | null>(null);
  readonly seeIn3d = input<SeeIn3dLink | null>(null);
  readonly selectedOutside = input<SelectedOutside | null>(null);
  readonly lacksSavedPlaces = input(false);
  readonly none = input('No vehicle drives by itself in this snapshot.');

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  constructor() {
    afterRenderEffect(() => {
      if (this.selectedOutside()) this.scrollToTheChosen();
    });
  }

  protected choose(vehicle: ListedVehicle): void {
    this.chosen.update((chosen) => (chosen === vehicle.id ? null : vehicle.id));
    afterNextRender(() => this.scrollToTheChosen(), { injector: this.injector });
  }

  private scrollToTheChosen(): void {
    for (const part of ['section.vehicle-details', 'button.vehicle[aria-expanded="true"]'])
      this.host.nativeElement.querySelector(part)?.scrollIntoView?.({ block: 'nearest' });
  }

  protected detailsId(index: number): string {
    return `vehicle-details-${index}`;
  }
}
