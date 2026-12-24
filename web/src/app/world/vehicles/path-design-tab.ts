import { Component, input } from '@angular/core';

import { ChosenRisk } from '../risks/chosen-risk';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { pathDesign } from './path-design';
import { PathDesignChoice } from './path-design-choice';

@Component({
  selector: 'app-path-design-tab',
  imports: [ChosenRisk, DesignRisksTab],
  template: `
    @let shown = design();
    <app-design-risks-tab
      [family]="pathDesign"
      [report]="shown.report()"
      [failed]="shown.failed()"
      [(picked)]="shown.picked"
      [(showUnused)]="shown.showUnused"
      [(unticked)]="shown.unticked"
    >
      @if (shown.details(); as chosen) {
        <app-chosen-risk
          kind="vehicle path design risk"
          [details]="chosen"
          [seeIn3d]="seeIn3d() ? shown.in3d() : null"
          (cleared)="shown.picked.set(null)"
        />
      } @else {
        <ng-content />
      }
    </app-design-risks-tab>
  `,
  styles: `
    :host {
      display: block;
    }
  `,
})
export class PathDesignTab {
  readonly design = input.required<PathDesignChoice>();
  readonly seeIn3d = input(false);

  protected readonly pathDesign = pathDesign;
}
