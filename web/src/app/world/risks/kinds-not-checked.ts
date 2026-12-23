import { Component, computed, input } from '@angular/core';

import { RiskKind } from './risk-kind';

@Component({
  selector: 'app-kinds-not-checked',
  template: `
    @if (notChecked().length > 0) {
      <details>
        <summary>Not fully checked: {{ titles() }}</summary>
        @for (kind of notChecked(); track kind.kind) {
          <p>
            <strong>{{ kind.title }}</strong>
          </p>
          <ul>
            @for (reason of kind.reasons; track $index) {
              <li>{{ reason }}</li>
            }
          </ul>
        }
      </details>
    }
  `,
  styles: `
    :host {
      display: block;
      color: var(--mat-sys-on-surface-variant);
    }

    details {
      padding: 6px 0;
    }

    summary {
      cursor: pointer;
    }

    p {
      margin: 8px 0 2px;
    }

    ul {
      margin: 0;
      padding-left: 18px;
    }

    li {
      padding: 2px 0;
    }
  `,
})
export class KindsNotChecked {
  readonly kinds = input.required<readonly RiskKind[]>();

  protected readonly notChecked = computed(() =>
    this.kinds().flatMap(({ kind, title, notCheckedBecause }) =>
      notCheckedBecause === null ? [] : [{ kind, title, reasons: notCheckedBecause.split('\n') }],
    ),
  );
  protected readonly titles = computed(() =>
    this.notChecked()
      .map(({ title }) => title)
      .join(', '),
  );
}
