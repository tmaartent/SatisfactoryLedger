import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { rowInView } from '../row-in-view';
import { ChosenRisk } from '../risks/chosen-risk';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { RiskCount } from '../risks/risk-count';
import { VehicleChoice } from './vehicle-choice';
import { ListedVehicle } from './vehicle-listing';

@Component({
  selector: 'app-vehicles-tab',
  imports: [ChosenRisk, KindsNotChecked, MatIconModule, MatProgressBarModule, RiskCount],
  templateUrl: './vehicles-tab.html',
  styleUrl: './vehicles-tab.scss',
})
export class VehiclesTab {
  readonly choice = input.required<VehicleChoice>();
  readonly none = input('No vehicle drives by itself in this snapshot.');
  readonly seeIn3d = input(false);

  private readonly showInView = rowInView({
    row: ['section.vehicle-details', 'button.vehicle[aria-expanded="true"]'],
    asksToShowTheRow: () => this.choice().asksToShowTheRow,
  });

  protected choose(vehicle: ListedVehicle): void {
    this.choice().chosen.update((chosen) => (chosen === vehicle.id ? null : vehicle.id));
    this.showInView();
  }

  protected detailsId(index: number): string {
    return `vehicle-details-${index}`;
  }
}
