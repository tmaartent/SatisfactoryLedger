import { Component, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { DroneListing } from './drone-listing';

@Component({
  selector: 'app-drones-tab',
  imports: [MatProgressBarModule],
  templateUrl: './drones-tab.html',
  styleUrl: './drones-tab.scss',
})
export class DronesTab {
  readonly listing = input.required<DroneListing>();
}
