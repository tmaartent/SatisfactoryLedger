import { Component, computed, input } from '@angular/core';

import { Lift } from './what-is-shown';

@Component({
  selector: 'app-lift-panel',
  templateUrl: './lift-panel.html',
  styleUrl: './lift-panel.scss',
  host: { role: 'group', 'aria-label': 'Floors' },
})
export class LiftPanel {
  readonly lift = input.required<Lift>();

  protected readonly fromTheTopDown = computed(() => [...this.lift().stops()].reverse());
  protected readonly all = computed(() => this.fromTheTopDown().every(({ shown }) => shown));
}
