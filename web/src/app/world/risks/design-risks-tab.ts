import { Component, computed, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { RouterLink } from '@angular/router';

import { SeeIn3dLink } from '../area/see-in-3d';
import { numberText } from '../risk-number';
import { designListing, DesignReport, DesignRisk, DesignRiskFamily } from './design-listing';

@Component({
  selector: 'app-design-risks-tab',
  imports: [MatButtonModule, MatProgressBarModule, RouterLink],
  templateUrl: './design-risks-tab.html',
  styleUrl: './design-risks-tab.scss',
})
export class DesignRisksTab<R extends DesignRisk, Order extends string> {
  readonly family = input.required<DesignRiskFamily<R, Order>>();
  readonly report = input.required<DesignReport<R, Order> | undefined>();
  readonly failed = input<string | null>(null);
  readonly picked = model<R | null>(null);
  readonly seeIn3d = input<SeeIn3dLink | null>(null);

  readonly showUnused = model(false);
  readonly unticked = model<ReadonlySet<R['kind']> | null>(null);

  protected readonly shown = computed(() => {
    const report = this.report();
    return report && { report, listing: designListing(this.family(), report, this.showUnused()) };
  });

  protected pick(risk: R): void {
    const unticked = this.unticked();
    if (unticked?.has(risk.kind)) this.toggle(risk.kind, unticked);
    this.picked.set(this.picked() === risk ? null : risk);
  }

  protected toggle(kind: R['kind'], unticked: ReadonlySet<R['kind']>): void {
    const next = new Set(unticked);
    if (!next.delete(kind)) next.add(kind);
    this.unticked.set(next);
  }

  protected colourOf(kind: R['kind']): string {
    return this.family().colours[kind];
  }

  protected readonly numberText = numberText;
}
