import { Component, computed, input, model } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

import { SeeIn3dLink } from '../area/see-in-3d';
import { numberText } from '../risk-number';
import { designListing, DesignReport, DesignRisk, DesignRiskFamily } from './design-listing';

@Component({
  selector: 'app-design-risks-tab',
  imports: [MatButtonModule, RouterLink],
  templateUrl: './design-risks-tab.html',
  styleUrl: './design-risks-tab.scss',
})
export class DesignRisksTab<R extends DesignRisk, Order extends string> {
  readonly family = input.required<DesignRiskFamily<R, Order>>();
  readonly report = input.required<DesignReport<R, Order>>();
  readonly picked = model<R | null>(null);
  readonly seeIn3d = input<SeeIn3dLink | null>(null);

  readonly showUnused = model(false);

  protected readonly listing = computed(() =>
    designListing(this.family(), this.report(), this.showUnused()),
  );

  protected colourOf(kind: R['kind']): string {
    return this.family().colours[kind];
  }

  protected readonly numberText = numberText;
}
