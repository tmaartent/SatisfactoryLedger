import { Component, input } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';

import { ChosenRisk } from '../risks/chosen-risk';
import { RailRiskChoice } from './rail-risk-choice';
import { TrainReport } from './train-risk-details';
import { TrainsTab } from './trains-tab';

@Component({
  selector: 'app-train-risks-tab',
  imports: [ChosenRisk, MatProgressBarModule, TrainsTab],
  template: `
    @let shown = choice();
    @if (failed(); as reason) {
      <p class="muted waiting">The trains' routes and risks couldn't be worked out: {{ reason }}</p>
    } @else if (report(); as report) {
      <app-trains-tab
        [trains]="report.trains"
        [riskKinds]="report.riskKinds"
        [notChecked]="report.notChecked"
        [allTrains]="report.allTrains"
        [(chosen)]="shown.chosen"
        [(picked)]="shown.pickedRisk"
      >
        @if (shown.riskDetails(); as chosen) {
          <app-chosen-risk
            kind="train risk"
            [details]="chosen"
            [seeIn3d]="seeIn3d() ? shown.riskIn3d() : null"
            (cleared)="shown.pickedRisk.set(null)"
          />
        } @else if (report.notChecked; as reason) {
          <p class="muted">The train risks weren't checked: {{ reason }}</p>
        } @else if (report.trains.length === 0) {
          <p class="muted">{{ none() }}</p>
        } @else {
          <ng-content />
        }
      </app-trains-tab>
    } @else {
      <mat-progress-bar mode="indeterminate" />
      <p class="muted waiting">The analysis service is working out the trains' routes and risks.</p>
    }
  `,
  styles: `
    :host {
      display: block;
    }

    p {
      margin: 0 0 8px;
    }

    .waiting {
      margin: 4px 16px;
    }
  `,
})
export class TrainRisksTab {
  readonly choice = input.required<RailRiskChoice>();
  readonly report = input.required<TrainReport | undefined>();
  readonly failed = input<string | null>(null);
  readonly none = input.required<string>();
  readonly seeIn3d = input(false);
}
