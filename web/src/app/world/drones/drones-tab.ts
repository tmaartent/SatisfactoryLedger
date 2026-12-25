import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  afterRenderEffect,
  inject,
  input,
} from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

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

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  constructor() {
    afterRenderEffect(() => {
      const { asksToShowTheRow } = this.choice();
      if (!asksToShowTheRow()) return;
      this.scrollTo('button[aria-pressed="true"]');
      asksToShowTheRow.set(false);
    });
  }

  protected pick(risk: ListedDroneRisk): void {
    this.choice().pickedRisk.update((picked) => (picked === risk ? null : risk));
    afterNextRender(() => this.scrollTo('app-chosen-risk h3'), { injector: this.injector });
  }

  private scrollTo(part: string): void {
    this.host.nativeElement.querySelector(part)?.scrollIntoView?.({ block: 'nearest' });
  }
}
