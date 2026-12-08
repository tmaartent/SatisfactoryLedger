import { Component, computed, inject, input, resource } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTableModule } from '@angular/material/table';
import { MatTooltipModule } from '@angular/material/tooltip';
import { Router, RouterLink } from '@angular/router';

import { Api } from '../api/api';
import { analyseFactory } from '../api/fn/world/analyse-factory';
import { FactoryInput } from '../api/models/factory-input';
import { FactoryOutput } from '../api/models/factory-output';
import { InputSource } from '../api/models/input-source';
import { InputSourceKind } from '../api/models/input-source-kind';
import { OutputDestination } from '../api/models/output-destination';
import { OutputDestinationKind } from '../api/models/output-destination-kind';
import { CatalogNames } from '../shared/catalog-names';
import { megawatts, perMinute } from '../shared/display';
import { problemMessage, whenAnalysed } from '../shared/problem';
import { AreaPage } from './area/area-page';
import { FactoryDeletion } from './factory-deletion';
import { FactoryDraft } from './factory-draft';
import { FindingsSummary } from './findings-summary';
import { GameIcon } from '../shared/game-icon';
import { loaded } from '../shared/loaded';
import { PrototypeSwitcher } from '../shared/prototype-switcher';
import {
  FactoryDesignRisksPrototype,
  prototypeNames,
  prototypeVariants,
} from './factory-design-risks-prototype/factory-design-risks.prototype';

@Component({
  selector: 'app-factory-page',
  imports: [
    GameIcon,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatTableModule,
    MatTooltipModule,
    FindingsSummary,
    AreaPage,
    FactoryDesignRisksPrototype,
    PrototypeSwitcher,
  ],
  providers: [FactoryDraft],
  templateUrl: './factory-page.html',
  styles: `
    .output {
      margin-bottom: 24px;
    }
    .destinations {
      display: flex;
      flex-wrap: wrap;
      gap: 4px 12px;
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .destinations li {
      display: inline-flex;
      gap: 4px;
    }
    .muted {
      color: var(--mat-sys-on-surface-variant);
    }
    .power {
      margin: 0 0 16px;
    }
    app-area-page {
      display: block;
      margin-bottom: 24px;
    }
    .short {
      color: var(--mat-sys-error);
    }
    .error {
      color: var(--mat-sys-error);
    }
    .name {
      flex: 1;
      min-width: 0;
      padding: 4px 8px;
      border: 1px solid var(--mat-sys-outline);
      border-radius: 8px;
      background: transparent;
      color: inherit;
      font: var(--mat-sys-headline-small);
    }

    .totals {
      padding-bottom: 12px;
      border-bottom: 1px solid var(--mat-sys-outline-variant);

      h3 {
        margin: 4px 0;
        font: var(--mat-sys-title-small);
      }

      ul {
        display: grid;
        gap: 4px;
        margin: 0 0 8px;
        padding: 0;
        list-style: none;
      }

      .rate {
        margin-left: 4px;
        font-weight: 600;
      }
    }
  `,
})
export class FactoryPage {
  private readonly api = inject(Api);
  private readonly router = inject(Router);
  private readonly deletion = inject(FactoryDeletion);
  protected readonly names = inject(CatalogNames);
  protected readonly draft = inject(FactoryDraft);

  readonly id = input.required<string>();
  readonly factoryId = input.required<string>();
  // PROTOTYPE (#218)
  readonly variant = input<string>();
  protected readonly v = computed(() => this.variant() ?? 'A');
  protected readonly variants = prototypeVariants;
  protected readonly variantNames = prototypeNames;

  protected readonly analysis = resource({
    params: () => ({ id: this.id(), factoryId: this.factoryId() }),
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => this.api.invoke$Response(analyseFactory, params), abortSignal),
  });

  constructor() {
    this.draft.saved$.pipe(takeUntilDestroyed()).subscribe(() => this.analysis.reload());
  }

  protected readonly outputColumns = [
    'item',
    'now',
    'atFullSpeed',
    'receiversNeed',
    'othersBring',
    'short',
    'sunk',
    'cannotLeave',
    'destinations',
  ];

  private readonly destinationLabels: Record<OutputDestinationKind, string> = {
    factory: 'Factory',
    noFactory: 'Machines of no factory',
    sink: 'AWESOME Sink',
    consumer: 'Consumer',
    storage: 'Storage and stations',
    nowhere: 'A belt or pipe that goes nowhere',
  };

  protected readonly inputColumns = ['item', 'now', 'atFullSpeed', 'short', 'sources'];

  private readonly sourceLabels: Record<InputSourceKind, string> = {
    factory: 'Factory',
    noFactory: 'Machines of no factory',
    building: 'Building',
    nowhere: 'A belt or pipe from nowhere',
  };

  protected sources(input: FactoryInput): InputSource[] {
    return input.sources;
  }

  protected sourceLabel(source: InputSource): string {
    if (source.building) {
      return this.names.building(source.building);
    }
    return source.factory ?? this.sourceLabels[source.kind];
  }

  protected destinations(output: FactoryOutput): OutputDestination[] {
    return output.destinations;
  }

  protected destinationLabel(destination: OutputDestination): string {
    if (destination.building) {
      return this.names.building(destination.building);
    }
    return destination.factory ?? this.destinationLabels[destination.kind];
  }

  protected async delete(): Promise<void> {
    const name = loaded(this.analysis)?.name;
    if (!name || !(await this.deletion.confirmAndDelete({ factoryId: this.factoryId(), name })))
      return;
    await this.router.navigate(['/snapshots', this.id(), 'map']);
  }

  protected readonly perMinute = perMinute;
  protected readonly megawatts = megawatts;
  protected readonly problem = problemMessage;
  protected readonly loaded = loaded;
}
