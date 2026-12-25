import { Component, input } from '@angular/core';

@Component({
  selector: 'app-risk-count',
  template: `{{ count() }}`,
  host: {
    class: 'risk-count',
    '[class.none]': 'count() === 0',
    '[attr.aria-label]': "count() + (count() === 1 ? ' risk' : ' risks')",
  },
  styles: `
    :host {
      display: inline-block;
      min-width: 20px;
      padding: 0 6px;
      border-radius: 10px;
      background: var(--mat-sys-error);
      color: var(--mat-sys-on-error);
      font: var(--mat-sys-label-small);
      line-height: 18px;
      text-align: center;
    }

    :host(.none) {
      background: none;
      color: var(--mat-sys-on-surface-variant);
    }
  `,
})
export class RiskCount {
  readonly count = input.required<number>();
}
