import { Component, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { rowInView } from '../row-in-view';
import { ChosenRisk } from '../risks/chosen-risk';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { RiskCount } from '../risks/risk-count';
import { DroneChoice } from './drones-on-the-map';
import { ListedDrone, ListedDroneRisk, PortWithoutAFlight } from './drone-listing';

@Component({
  selector: 'app-drones-tab',
  imports: [ChosenRisk, KindsNotChecked, MatProgressBarModule, RiskCount],
  templateUrl: './drones-tab.html',
  styleUrl: './drones-tab.scss',
})
export class DronesTab {
  readonly choice = input.required<DroneChoice>();

  private readonly showInView = rowInView({
    row: ['section.drone-details', 'button.row[aria-expanded="true"]'],
    asksToShowTheRow: () => this.choice().asksToShowTheRow,
  });

  protected choose(row: ListedDrone | PortWithoutAFlight): void {
    this.choice().chosen.update((chosen) => (chosen === row.id ? null : row.id));
    this.showInView();
  }

  protected detailsId(index: number): string {
    return `drone-details-${index}`;
  }

  protected pick(risk: ListedDroneRisk): void {
    this.choice().pickedRisk.update((picked) => (picked === risk ? null : risk));
    this.showInView(['app-chosen-risk h3']);
  }
}
