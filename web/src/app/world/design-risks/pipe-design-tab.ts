import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, model } from '@angular/core';
import { RouterLink } from '@angular/router';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import {
  DesignRiskListing,
  DesignRiskNames,
  kindGroups,
  machineSummary,
  pipeDesignLooks,
  PipeRisk,
  placementTexts,
} from './design-risk-list';
import { numberText } from '../risk-number';

@Component({
  imports: [NgTemplateOutlet, RouterLink],
  selector: 'app-pipe-design-tab',
  templateUrl: './pipe-design-tab.html',
  styleUrl: './pipe-design-tab.scss',
})
export class PipeDesignTab {
  readonly kinds = input.required<DesignRiskKindResponse[]>();
  readonly listing = input.required<DesignRiskListing>();
  readonly names = input.required<DesignRiskNames>();
  readonly partsLinkToPlace = input(false);
  readonly showUnconnected = model(false);
  readonly unticked = model<ReadonlySet<DesignRiskKind>>(new Set());
  readonly picked = model<PipeRisk | null>(null);

  protected readonly groups = computed(() => kindGroups(this.kinds(), this.listing().listed));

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

  protected holdsPicked(parts: PipeRisk[]): boolean {
    const picked = this.picked();
    return picked !== null && parts.includes(picked);
  }

  protected machines(part: PipeRisk): string {
    return machineSummary(part.machines, this.names().building);
  }
}
