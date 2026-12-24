import { Component, input } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';

import { problemMessage } from '../../shared/problem';
import { PipeDesignTab } from './pipe-design-tab';
import { PipeRiskChoice } from './pipe-risk-choice';

@Component({
  selector: 'app-pipe-risks-tab',
  imports: [MatButtonModule, MatProgressBarModule, PipeDesignTab, RouterLink],
  template: `
    @let shown = choice();
    @if (shown.answer.error(); as error) {
      <p class="muted waiting">The design risks couldn't be worked out: {{ problem(error) }}</p>
    } @else if (shown.report(); as report) {
      <app-pipe-design-tab
        [kinds]="report.kinds"
        [listing]="shown.listing()"
        [names]="shown.names()"
        [partsLinkToPlace]="partsLinkToPlace()"
        [(showUnconnected)]="shown.showUnused"
        [(unticked)]="shown.unticked"
        [(picked)]="shown.picked"
      >
        @if (shown.details(); as chosen) {
          <section class="chosen-risk" aria-label="Chosen pipe design risk">
            <h3>{{ chosen.title }}</h3>
            <p>
              <strong>{{ chosen.piece }}</strong>
              <span class="muted"> · {{ chosen.machines }}</span>
            </p>
            @for (number of chosen.numbers; track $index) {
              <p>{{ number }}</p>
            }
            @if (seeIn3d() && chosen.seeIn3d; as link) {
              <a mat-stroked-button [routerLink]="link.route" [queryParams]="link.query"
                >See in 3D</a
              >
            }
            <button mat-button type="button" (click)="shown.picked.set(null)">Clear</button>
          </section>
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

    .chosen-risk {
      margin-bottom: 8px;
      padding-bottom: 8px;
      border-bottom: 1px solid rgb(128 128 128 / 25%);

      h3 {
        margin: 8px 0 4px;
      }

      p {
        margin: 2px 0;
      }

      a {
        margin: 6px 8px 0 0;
      }
    }
  `,
})
export class PipeRisksTab {
  readonly choice = input.required<PipeRiskChoice>();
  readonly partsLinkToPlace = input(false);
  readonly seeIn3d = input(false);

  protected readonly problem = problemMessage;
}
