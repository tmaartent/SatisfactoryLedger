import { Component, input } from '@angular/core';

import { VehiclePathFacts } from './vehicle-path-facts';

@Component({
  selector: 'app-vehicle-path-info',
  template: `
    @let shown = path();
    <section class="picked-vehicle-path" aria-label="Vehicle path">
      <h3>{{ shown.type }}</h3>
      @for (line of shown.lines; track line) {
        <p>{{ line }}</p>
      }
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
  `,
})
export class VehiclePathInfo {
  readonly path = input.required<VehiclePathFacts>();
}
