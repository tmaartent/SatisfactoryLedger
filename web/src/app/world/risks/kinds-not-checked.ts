import { Component, computed, input } from '@angular/core';

import { RiskKind } from './risk-kind';

@Component({
  selector: 'app-kinds-not-checked',
  template: `
    @for (kind of notChecked(); track kind.kind) {
      <p>
        <strong>{{ kind.title }}</strong> · {{ kind.notCheckedBecause }}
      </p>
    }
  `,
  styles: `
    :host {
      display: block;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class KindsNotChecked {
  readonly kinds = input.required<readonly RiskKind[]>();

  protected readonly notChecked = computed(() =>
    this.kinds().filter(({ notCheckedBecause }) => notCheckedBecause !== null),
  );
}
