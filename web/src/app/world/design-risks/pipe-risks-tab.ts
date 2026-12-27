import { Component, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { problemMessage } from '../../shared/problem';
import { ChosenRisk } from '../risks/chosen-risk';
import { PipeDesignTab } from './pipe-design-tab';
import { PipeRiskChoice } from './pipe-risk-choice';

@Component({
  selector: 'app-pipe-risks-tab',
  imports: [ChosenRisk, MatProgressBarModule, PipeDesignTab],
  template: `
    @let shown = choice();
    @if (shown.answer.error(); as error) {
      <p class="muted waiting">The design risks couldn't be worked out: {{ problem(error) }}</p>
    } @else if (shown.report(); as report) {
      <app-pipe-design-tab
        [kinds]="report.kinds"
        [listing]="shown.listing()"
        [buildingName]="shown.buildingName"
        [partsLinkToPlace]="partsLinkToPlace()"
        [(showUnconnected)]="shown.showUnused"
        [(unticked)]="shown.unticked"
        [(picked)]="shown.picked"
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
      </app-pipe-design-tab>
    } @else {
      <mat-progress-bar mode="indeterminate" />
      <p class="muted waiting">The analysis service is working out the pipe design risks.</p>
    }
  `,
  styles: `
    :host {
      display: block;
      overflow-anchor: none;
    }

    .waiting {
      margin: 4px 16px;
    }
  `,
})
export class PipeRisksTab {
  readonly choice = input.required<PipeRiskChoice>();
  readonly partsLinkToPlace = input(false);
  readonly seeIn3d = input(false);

  protected readonly problem = problemMessage;
}
