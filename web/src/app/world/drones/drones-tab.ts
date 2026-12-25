import { Component, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { rowInView } from '../row-in-view';
import { ChosenRisk } from '../risks/chosen-risk';
import { KindsNotChecked } from '../risks/kinds-not-checked';
import { RiskCount } from '../risks/risk-count';
import { DroneChoice } from './drones-on-the-map';
import { droneColour } from './drone-colours';
import { ListedDroneRisk } from './drone-listing';

@Component({
  selector: 'app-drones-tab',
  imports: [ChosenRisk, KindsNotChecked, MatProgressBarModule, RiskCount],
  templateUrl: './drones-tab.html',
  styleUrl: './drones-tab.scss',
})
export class DronesTab {
  readonly choice = input.required<DroneChoice>();
  protected readonly colour = droneColour;

  private readonly showInView = rowInView({
    row: ['button[aria-pressed="true"]'],
    asksToShowTheRow: () => this.choice().asksToShowTheRow,
  });

  protected pick(risk: ListedDroneRisk): void {
    this.choice().pickedRisk.update((picked) => (picked === risk ? null : risk));
    this.showInView(['app-chosen-risk h3']);
  }
}
