import { Component, input, output } from '@angular/core';

import { ListedVehicle } from './vehicle-listing';
import { VehiclePathFacts } from './vehicle-path-facts';

export interface PressedPath {
  readonly facts: VehiclePathFacts;
  readonly vehicles: readonly ListedVehicle[] | null;
}

@Component({
  selector: 'app-vehicle-path-info',
  template: `
    @let shown = path();
    <section class="vehicle-path" aria-label="Vehicle path">
      <h3>{{ shown.facts.type }}</h3>
      @for (line of shown.facts.lines; track line) {
        <p>{{ line }}</p>
      }
      @if (listsVehicles()) {
        @if (!shown.vehicles) {
          <p class="driven-by">Which vehicles drive here isn't known</p>
        } @else if (shown.vehicles.length === 0) {
          <p class="driven-by">No vehicle's route drives here</p>
        } @else {
          <p class="driven-by">Vehicles whose route drives here:</p>
          <ul aria-label="Vehicles whose route drives here">
            @for (vehicle of shown.vehicles; track vehicle.id) {
              <li>
                <button type="button" (click)="vehiclePressed.emit(vehicle.id)">
                  <span class="swatch" [style.--vehicle]="vehicle.colour"></span>
                  <span class="name">{{ vehicle.name }}</span>
                  <span class="kind">{{ vehicle.kind }}</span>
                </button>
              </li>
            }
          </ul>
        }
      }
    </section>
  `,
  styles: `
    .vehicle-path {
      h3 {
        margin: 0 0 4px;
      }

      p {
        margin: 2px 0;
      }

      .driven-by {
        margin-top: 8px;
        font-weight: 500;
      }

      ul {
        margin: 0;
        padding: 0;
        list-style: none;
      }
    }

    button {
      display: flex;
      align-items: center;
      gap: 8px;
      width: 100%;
      min-height: 32px;
      padding: 4px;
      border: 0;
      border-radius: 4px;
      background: none;
      color: inherit;
      font: inherit;
      text-align: left;
      cursor: pointer;

      &:hover,
      &:focus-visible {
        background: color-mix(in srgb, currentcolor 10%, transparent);
      }
    }

    .swatch {
      flex: none;
      box-sizing: border-box;
      width: 12px;
      height: 12px;
      border: 1px solid #000;
      border-radius: 50%;
      background: var(--vehicle);
    }

    .name {
      flex: 1;
      min-width: 0;
      overflow-wrap: anywhere;
      text-decoration: underline;
    }

    .kind {
      flex: none;
    }
  `,
})
export class VehiclePathInfo {
  readonly path = input.required<PressedPath>();
  readonly listsVehicles = input(true);
  readonly vehiclePressed = output<string>();
}
