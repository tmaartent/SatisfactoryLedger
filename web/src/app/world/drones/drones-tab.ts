import { Component, ElementRef, afterRenderEffect, inject, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { DroneChoice } from './drones-on-the-map';
import { flightLineColour } from './flight-line';

@Component({
  selector: 'app-drones-tab',
  imports: [MatProgressBarModule],
  templateUrl: './drones-tab.html',
  styleUrl: './drones-tab.scss',
})
export class DronesTab {
  readonly choice = input.required<DroneChoice>();
  protected readonly lineColour = flightLineColour;

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  constructor() {
    afterRenderEffect(() => {
      const { asksToShowTheRow } = this.choice();
      if (!asksToShowTheRow()) return;
      this.host.nativeElement
        .querySelector('button[aria-pressed="true"]')
        ?.scrollIntoView?.({ block: 'nearest' });
      asksToShowTheRow.set(false);
    });
  }
}
