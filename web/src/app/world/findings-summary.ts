import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';

import { AnalysisResponse } from '../api/models/analysis-response';
import { MachineLimit } from '../api/models/machine-limit';
import { ShownStatus } from './shown-status';

interface Count {
  figure: number;
  label: string;
  tone?: 'good' | 'bad';
  status?: ShownStatus;
}

@Component({
  selector: 'app-findings-summary',
  imports: [NgTemplateOutlet, MatCardModule, MatIconModule, MatTooltipModule],
  templateUrl: './findings-summary.html',
  styleUrl: './findings-summary.scss',
})
export class FindingsSummary {
  readonly findings =
    input.required<Pick<AnalysisResponse, 'summary' | 'generatorSummary' | 'settled'>>();
  readonly selectable = input(false);
  readonly shown = input<ShownStatus | null>(null);
  readonly show = output<ShownStatus | null>();
  readonly bottlenecks = input<number | null>(null);

  protected readonly machines = computed<Count[]>(() => {
    const summary = this.findings().summary;
    const of = (limit: MachineLimit): ShownStatus => ({ of: 'machines', limit });
    return [
      { figure: summary.machines, label: 'machines' },
      { figure: summary.running, label: 'at 100%', tone: 'good', status: of('none') },
      { figure: summary.starved, label: 'starved', tone: 'bad', status: of('starved') },
      {
        figure: summary.outputBlocked,
        label: 'output blocked',
        tone: 'bad',
        status: of('outputBlocked'),
      },
      { figure: summary.noRecipe, label: 'without a recipe', status: of('noRecipe') },
    ];
  });

  protected readonly generators = computed<Count[]>(() => {
    const summary = this.findings().generatorSummary;
    const of = (limit: MachineLimit): ShownStatus => ({ of: 'generators', limit });
    return [
      { figure: summary.generators, label: 'generators' },
      { figure: summary.running, label: 'at 100%', tone: 'good', status: of('none') },
      { figure: summary.starved, label: 'starved', tone: 'bad', status: of('starved') },
      {
        figure: summary.outputBlocked,
        label: 'output blocked',
        tone: 'bad',
        status: of('outputBlocked'),
      },
      { figure: summary.fuelUnknown, label: 'fuel unknown' },
    ];
  });

  protected readonly bottleneckCounts = computed<Count[]>(() => {
    const bottlenecks = this.bottlenecks();
    return bottlenecks === null
      ? []
      : [
          {
            figure: bottlenecks,
            label: bottlenecks === 1 ? 'bottleneck' : 'bottlenecks',
            tone: bottlenecks > 0 ? 'bad' : 'good',
            status: { of: 'bottlenecks' },
          },
        ];
  });

  protected clickable(count: Count): ShownStatus | null {
    return this.selectable() && count.status && count.figure > 0 ? count.status : null;
  }

  protected isShown(count: Count): boolean {
    const shown = this.shown();
    return !!shown && !!count.status && sameStatus(shown, count.status);
  }

  protected toggle(count: Count): void {
    const status = this.clickable(count);
    if (status) this.show.emit(this.isShown(count) ? null : status);
  }
}

function sameStatus(a: ShownStatus, b: ShownStatus): boolean {
  if (a.of === 'bottlenecks' || b.of === 'bottlenecks') return a.of === b.of;
  return a.of === b.of && a.limit === b.limit;
}
