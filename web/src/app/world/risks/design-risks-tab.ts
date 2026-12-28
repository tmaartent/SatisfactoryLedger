import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, linkedSignal, model } from '@angular/core';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Params, RouterLink } from '@angular/router';

import { numberText } from '../risk-number';
import { designListing, DesignReport, DesignRisk, DesignRiskFamily } from './design-listing';

@Component({
  selector: 'app-design-risks-tab',
  imports: [MatProgressBarModule, NgTemplateOutlet, RouterLink],
  templateUrl: './design-risks-tab.html',
  styleUrl: './design-risks-tab.scss',
})
export class DesignRisksTab<R extends DesignRisk, Order extends string> {
  readonly family = input.required<DesignRiskFamily<R, Order>>();
  readonly report = input.required<DesignReport<R, Order> | undefined>();
  readonly failed = input<string | null>(null);
  readonly placeLink = input<((risk: R) => Params) | null>(null);
  readonly picked = model<R | null>(null);

  readonly showUnused = model(false);
  readonly unticked = model<ReadonlySet<R['kind']> | null>(null);

  protected readonly shown = computed(() => {
    const report = this.report();
    return report && { report, listing: designListing(this.family(), report, this.showUnused()) };
  });

  protected readonly kindsPickedFrom = linkedSignal<R | null, ReadonlySet<R['kind']>>({
    source: this.picked,
    computation: (picked, before) =>
      picked ? new Set(before?.value).add(picked.kind) : (before?.value ?? new Set()),
  });

  protected pickOrLetGo(risk: R): void {
    if (this.picked() === risk) this.picked.set(null);
    else this.pick(risk);
  }

  protected pick(risk: R): void {
    const unticked = this.unticked();
    if (unticked?.has(risk.kind)) this.toggle(risk.kind, unticked);
    this.picked.set(risk);
  }

  protected toggle(kind: R['kind'], unticked: ReadonlySet<R['kind']>): void {
    const next = new Set(unticked);
    if (!next.delete(kind)) next.add(kind);
    this.unticked.set(next);
  }

  protected colourOf(kind: R['kind']): string {
    return this.family().colourOf(kind);
  }

  protected readonly numberText = numberText;
}
