import { Component, computed, input } from '@angular/core';

import { ChosenRisk } from '../risks/chosen-risk';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { PipeRisk } from './pipe-design';
import { PipeRiskChoice } from './pipe-risk-choice';

@Component({
  selector: 'app-pipe-risks-tab',
  imports: [ChosenRisk, DesignRisksTab],
  template: `
    @let shown = choice();
    <app-design-risks-tab
      [family]="shown.family"
      [report]="shown.report()"
      [failed]="shown.failed()"
      [placeLink]="placeLink()"
      [(picked)]="shown.picked"
      [(showUnused)]="shown.showUnused"
      [(unticked)]="shown.unticked"
    >
      @if (shown.details(); as chosen) {
        <app-chosen-risk
          kind="pipe design risk"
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
      overflow-anchor: none;
    }
  `,
})
export class PipeRisksTab {
  readonly choice = input.required<PipeRiskChoice>();
  readonly partsLinkToPlace = input(false);
  readonly seeIn3d = input(false);

  protected readonly placeLink = computed(() =>
    this.partsLinkToPlace() ? ({ piece }: PipeRisk) => ({ focus: piece }) : null,
  );
}
