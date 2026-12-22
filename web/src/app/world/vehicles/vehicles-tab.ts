import { Component, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { VehicleListing } from './vehicle-listing';

@Component({
  selector: 'app-vehicles-tab',
  imports: [MatIconModule, MatProgressBarModule],
  templateUrl: './vehicles-tab.html',
  styleUrl: './vehicles-tab.scss',
})
export class VehiclesTab {
  readonly listing = input.required<VehicleListing>();
}
