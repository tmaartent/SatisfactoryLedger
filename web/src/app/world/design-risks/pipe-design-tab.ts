import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, model, signal } from '@angular/core';

import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { NeedlessPartResponse } from '../../api/models/needless-part-response';
import {
  DesignRiskNames,
  kindGroups,
  pipeDesignLooks,
  machineSummary,
  numberText,
  PipeDesignGroup,
  PipeDesignKind,
  PipeDesignKindText,
  PipeDesignPart,
  placementTexts,
} from './design-risk-list';

@Component({
  imports: [NgTemplateOutlet],
  selector: 'app-pipe-design-tab',
  templateUrl: './pipe-design-tab.html',
  styleUrl: './pipe-design-tab.scss',
})
export class PipeDesignTab {
  readonly report = input.required<DesignRisksResponse>();
  readonly risks = input.required<DesignRiskResponse[]>();
  readonly names = input.required<DesignRiskNames>();
  readonly needlessParts = input.required<NeedlessPartResponse[]>();
  readonly unticked = model<ReadonlySet<PipeDesignKind>>(new Set());
  readonly focused = model<PipeDesignPart | null>(null);

  protected readonly risksSection = computed(() =>
    sectionOf(kindGroups(this.report().kinds, this.risks())),
  );
  protected readonly needlessSection = computed(() =>
    sectionOf(kindGroups(this.report().needlessKinds, this.needlessParts())),
  );
  protected readonly opened = signal<PipeDesignKind | null>(null);

  protected readonly numberText = numberText;

  protected colourOf(kind: PipeDesignKind): string {
    return pipeDesignLooks[kind].colour;
  }

  protected placementText(placement: SecondaryOutputPlacement): string {
    return placementTexts[placement];
  }

  protected open(kind: PipeDesignKind): void {
    this.opened.update((opened) => (opened === kind ? null : kind));
  }

  protected toggle(kind: PipeDesignKind): void {
    this.unticked.update((unticked) => {
      const next = new Set(unticked);
      if (!next.delete(kind)) next.add(kind);
      return next;
    });
  }

  protected machines(part: PipeDesignPart): string {
    return machineSummary(part.machines, this.names().building);
  }
}

function sectionOf<Kind extends PipeDesignKindText, Part extends PipeDesignPart>(
  groups: PipeDesignGroup<Kind, Part>[],
) {
  return {
    found: groups.filter((group) => group.parts.length),
    nothingFound: groups
      .filter((group) => group.kind.checked && group.parts.length === 0)
      .map((group) => group.kind),
    notChecked: groups.filter((group) => !group.kind.checked).map((group) => group.kind),
  };
}
