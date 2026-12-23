import { Component, computed, input } from '@angular/core';

import { DesignRiskDetails } from './design-listing';

export interface Concerned {
  name: string;
  colour: string;
  heldUp?: boolean;
}

export interface ShownRisk extends DesignRiskDetails {
  sticksOut?: string | null;
  about?: string | null;
  trains?: readonly Concerned[];
  vehicles?: readonly Concerned[];
}

@Component({
  selector: 'app-risk-details',
  template: `
    @let shown = details();
    <p class="muted">{{ shown.order }}</p>
    <h3>{{ shown.title }}</h3>
    <p>{{ shown.summary }}</p>
    <p>
      <strong>{{ shown.place }}</strong>
      @if (shown.about; as about) {
        <span> · {{ about }}</span>
      }
    </p>
    @if (shown.sticksOut; as sticksOut) {
      <p>{{ sticksOut }}</p>
    }
    @for (concerned of concerns(); track concerned.label) {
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

    :host-context(.chosen-risk) {
      h3 {
        margin: 8px 0 4px;
      }

      p {
        margin: 2px 0;
      }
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

  protected readonly concerns = computed(() => {
    const { trains = [], vehicles = [] } = this.details();
    return [
      { label: 'Its trains', those: trains },
      { label: 'Vehicles it concerns', those: vehicles },
    ].filter(({ those }) => those.length > 0);
  });
}
