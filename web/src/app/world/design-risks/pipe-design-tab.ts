import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, model } from '@angular/core';
import { RouterLink } from '@angular/router';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import {
  designRiskListing,
  DesignRiskNames,
  kindGroups,
  machineSummary,
  numberText,
  pipeDesignLooks,
  placementTexts,
} from './design-risk-list';

@Component({
  imports: [NgTemplateOutlet, RouterLink],
  selector: 'app-pipe-design-tab',
  templateUrl: './pipe-design-tab.html',
  styleUrl: './pipe-design-tab.scss',
})
export class PipeDesignTab {
  readonly report = input.required<DesignRisksResponse>();
  readonly risks = input.required<DesignRiskResponse[]>();
  readonly names = input.required<DesignRiskNames>();
  readonly partsLinkToPlace = input(false);
  readonly showUnconnected = model(false);
  readonly unticked = model<ReadonlySet<DesignRiskKind>>(new Set());
  readonly focused = model<DesignRiskResponse | null>(null);

  protected readonly listing = computed(() =>
    designRiskListing(this.risks(), this.showUnconnected()),
  );
  protected readonly groups = computed(() =>
    kindGroups(this.report().kinds, this.listing().listed),
  );

  protected readonly numberText = numberText;

  protected colourOf(kind: DesignRiskKind): string {
    return pipeDesignLooks[kind].colour;
  }

  protected placementText(placement: SecondaryOutputPlacement): string {
    return placementTexts[placement];
  }

  protected toggle(kind: DesignRiskKind): void {
    this.unticked.update((unticked) => {
      const next = new Set(unticked);
      if (!next.delete(kind)) next.add(kind);
      return next;
    });
  }

  protected machines(part: DesignRiskResponse): string {
    return machineSummary(part.machines, this.names().building);
  }
}
