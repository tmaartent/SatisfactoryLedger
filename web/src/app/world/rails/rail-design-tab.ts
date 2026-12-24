import { Component, input } from '@angular/core';

import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { ChosenRisk } from '../risks/chosen-risk';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { railDesign } from './rail-design';
import { RailRiskChoice } from './rail-risk-choice';

@Component({
  selector: 'app-rail-design-tab',
  imports: [ChosenRisk, DesignRisksTab],
  template: `
    @let shown = choice();
    <app-design-risks-tab
      [family]="railDesign"
      [report]="report()"
      [failed]="failed()"
      [(picked)]="shown.pickedDesignRisk"
      [(showUnused)]="shown.showUnusedDesignRisks"
    >
      @if (shown.designDetails(); as chosen) {
        <app-chosen-risk
          kind="rail design risk"
          [details]="chosen"
          [seeIn3d]="seeIn3d() ? shown.designRiskIn3d() : null"
          (cleared)="shown.pickedDesignRisk.set(null)"
        />
      } @else if (report()?.notCheckedBecause; as reason) {
        <p class="muted">The rail design risks weren't checked: {{ reason }}</p>
      } @else {
        <ng-content />
      }
    </app-design-risks-tab>
  `,
  styles: `
    :host {
      display: block;
    }

    p {
      margin: 0 0 8px;
    }
  `,
})
export class RailDesignTab {
  readonly choice = input.required<RailRiskChoice>();
  readonly report = input.required<RailDesignRisksResponse | undefined>();
  readonly failed = input<string | null>(null);
  readonly seeIn3d = input(false);

  protected readonly railDesign = railDesign;
}
