import { Component, computed, input, model, signal } from '@angular/core';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import {
  DesignRiskNames,
  designRiskGroups,
  designRiskLooks,
  machineSummary,
  numberText,
  placementTexts,
} from './design-risk-list';

@Component({
  selector: 'app-pipe-design-tab',
  templateUrl: './pipe-design-tab.html',
  styleUrl: './pipe-design-tab.scss',
})
export class PipeDesignTab {
  readonly report = input.required<DesignRisksResponse>();
  readonly risks = input.required<DesignRiskResponse[]>();
  readonly names = input.required<DesignRiskNames>();
  readonly unticked = model<ReadonlySet<DesignRiskKind>>(new Set());
  readonly focused = model<DesignRiskResponse | null>(null);

  private readonly groups = computed(() => designRiskGroups(this.report(), this.risks()));
  protected readonly found = computed(() => this.groups().filter((group) => group.risks.length));
  protected readonly nothingFound = computed(() =>
    this.groups()
      .filter((group) => group.kind.checked && group.risks.length === 0)
      .map((group) => group.kind),
  );
  protected readonly notChecked = computed(() =>
    this.groups()
      .filter((group) => !group.kind.checked)
      .map((group) => group.kind),
  );
  protected readonly opened = signal<DesignRiskKind | null>(null);

  protected readonly looks = designRiskLooks;
  protected readonly numberText = numberText;
  protected readonly placementTexts = placementTexts;

  protected open(kind: DesignRiskKind): void {
    this.opened.update((opened) => (opened === kind ? null : kind));
  }

  protected toggle(kind: DesignRiskKind): void {
    this.unticked.update((unticked) => {
      const next = new Set(unticked);
      if (!next.delete(kind)) next.add(kind);
      return next;
    });
  }

  protected machines(risk: DesignRiskResponse): string {
    return machineSummary(risk.machines, this.names().building);
  }
}
