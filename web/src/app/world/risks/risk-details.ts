import { Component, input } from '@angular/core';

import { DesignRiskDetails } from './design-listing';

export interface Concerned {
  name: string;
  colour: string;
  heldUp?: boolean;
}

export interface ConcernedList {
  readonly label: string;
  readonly those: readonly Concerned[];
}

export interface ShownRisk extends DesignRiskDetails {
  sticksOut?: string | null;
  about?: string | null;
  numbers?: readonly string[];
  concerned?: ConcernedList;
}

@Component({
  selector: 'app-risk-details',
  template: `
    @let shown = details();
    @if (shown.order) {
      <p class="muted">{{ shown.order }}</p>
    }
    <h3>{{ shown.title }}</h3>
    @if (shown.summary) {
      <p>{{ shown.summary }}</p>
    }
    <p>
      <strong>{{ shown.place }}</strong>
      @if (shown.about; as about) {
        <span> · {{ about }}</span>
      }
    </p>
    @if (shown.sticksOut; as sticksOut) {
      <p>{{ sticksOut }}</p>
    }
    @for (number of shown.numbers ?? []; track $index) {
      <p>{{ number }}</p>
    }
    @if (shown.concerned; as concerned) {
      <ul class="concerned" [attr.aria-label]="concerned.label">
        @for (one of concerned.those; track $index) {
          <li>
            <span class="swatch" [style.background]="one.colour"></span>
            {{ one.name }}
            @if (one.heldUp) {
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

    .concerned {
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
export class RiskDetails {
  readonly details = input.required<ShownRisk>();
}
