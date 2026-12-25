import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  afterRenderEffect,
  inject,
  input,
} from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';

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

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  constructor() {
    afterRenderEffect(() => {
      const { asksToShowTheRow } = this.choice();
      if (!asksToShowTheRow()) return;
      this.scrollToTheChosen();
      asksToShowTheRow.set(false);
    });
  }

  protected choose(vehicle: ListedVehicle): void {
    this.choice().chosen.update((chosen) => (chosen === vehicle.id ? null : vehicle.id));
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
