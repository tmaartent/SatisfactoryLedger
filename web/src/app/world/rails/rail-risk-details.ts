import { Component, computed, input } from '@angular/core';

import { DesignRiskDetails } from '../risks/design-listing';
import { TrainRiskDetails, TrainRiskTrain } from './train-risk-details';

@Component({
  selector: 'app-rail-risk-details',
  template: `
    @let shown = details();
    <p class="muted">{{ shown.order }}</p>
    <h3>{{ shown.title }}</h3>
    <p>{{ shown.summary }}</p>
    <p>
      <strong>{{ shown.place }}</strong>
    </p>
    @if (sticksOut(); as sticksOut) {
      <p>{{ sticksOut }}</p>
    }
    @if (trains().length > 0) {
      <ul class="risk-trains" aria-label="Its trains">
        @for (train of trains(); track $index) {
          <li>
            <span class="swatch" [style.background]="train.colour"></span>
            {{ train.name }}
            @if (train.heldUp) {
              <span class="muted">held up</span>
            }
          </li>
        }
      </ul>
    }
  `,
  styles: `
    :host {
      display: contents;
    }

    .muted {
      color: var(--mat-sys-on-surface-variant);
    }

    :host-context(.panel) p {
      margin: 0;
    }

    :host-context(.risk-card) {
      h3 {
        margin: 0 0 4px;
        font: var(--mat-sys-title-small);
      }

      p {
        margin: 0 0 4px;
      }
    }

    .risk-trains {
      margin: 0 0 8px;
      padding: 0;
      list-style: none;

      li {
        display: flex;
        gap: 8px;
        align-items: center;
      }
    }

    .swatch {
      width: 12px;
      height: 12px;
      border-radius: 2px;
    }
  `,
})
export class RailRiskDetails {
  readonly details = input.required<DesignRiskDetails | TrainRiskDetails>();

  protected readonly sticksOut = computed(() => {
    const shown = this.details();
    return 'sticksOut' in shown ? shown.sticksOut : null;
  });

  protected readonly trains = computed((): TrainRiskTrain[] => {
    const shown = this.details();
    return 'trains' in shown ? shown.trains : [];
  });
}
