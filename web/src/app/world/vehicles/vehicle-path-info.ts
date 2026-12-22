import { Component, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';

import { VehiclePathFacts } from './vehicle-path-facts';

@Component({
  selector: 'app-vehicle-path-info',
  imports: [MatButtonModule],
  template: `
    @let shown = path();
    <section class="picked-vehicle-path" aria-label="Vehicle path">
      <h3>{{ shown.type }}</h3>
      <p>{{ shown.network }}</p>
      @if (shown.legacy) {
        <p>Legacy path: made from a route recorded before 1.2, so it can't be edited</p>
      }
      @if (shown.verdicts.length > 0) {
        <table>
          <caption>
            The game's verdict per vehicle type
          </caption>
          <thead>
            <tr>
              <th scope="col">Vehicle</th>
              <th scope="col">Verdict</th>
              <th scope="col">Virtual length</th>
            </tr>
          </thead>
          <tbody>
            @for (verdict of shown.verdicts; track verdict.vehicle) {
              <tr>
                <td>{{ verdict.vehicle }}</td>
                <td>{{ verdict.verdict }}</td>
                <td>{{ verdict.virtualLength }}</td>
              </tr>
            }
          </tbody>
        </table>
      } @else {
        <p>The game has neither judged nor measured this path</p>
      }
      <button mat-button type="button" (click)="cleared.emit()">Clear</button>
    </section>
  `,
  styles: `
    .picked-vehicle-path {
      padding-bottom: 8px;
      margin-bottom: 8px;
    }

    h3 {
      margin: 8px 0 4px;
    }

    p {
      margin: 2px 0;
    }

    table {
      margin-top: 6px;
      border-collapse: collapse;
    }

    caption {
      text-align: left;
      font-size: 0.85em;
      opacity: 0.75;
    }

    th,
    td {
      padding: 2px 8px 2px 0;
      text-align: left;
    }
  `,
})
export class VehiclePathInfo {
  readonly path = input.required<VehiclePathFacts>();
  readonly cleared = output();
}
