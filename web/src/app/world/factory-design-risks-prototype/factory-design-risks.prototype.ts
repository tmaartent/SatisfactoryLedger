// PROTOTYPE for #218 (Design risks on a factory's page): four variants, switched with ?variant=A|B|C|D
// on the real factory page. Throwaway: lives on the prototype/factory-design-risks branch only.
import { Component, computed, inject, input, resource, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';

import { Api } from '../../api/api';
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { getFactory } from '../../api/fn/world/get-factory';
import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { CatalogNames } from '../../shared/catalog-names';
import { loaded } from '../../shared/loaded';
import {
  designRiskLooks,
  machineSummary,
  numberText,
  placementTexts,
} from '../map/design-risk-list';

export const prototypeVariants = ['A', 'B', 'C', 'D'];
export const prototypeNames = [
  'Section by kind',
  'Table of risks',
  'Beside the totals',
  'Count and a link',
];

interface Group {
  kind: DesignRiskKindResponse;
  risks: DesignRiskResponse[];
}

@Component({
  selector: 'app-factory-design-risks-prototype',
  imports: [RouterLink, MatIconModule, MatTableModule],
  template: `
    @switch (variant()) {
      @case ('A') {
        <h2>Pipe design</h2>
        <p class="muted">
          {{ risks().length }} design risks in pipes that reach this factory's machines. What the
          Pipeline Manual says will fail, whether or not it fails now.
        </p>
        @for (group of groups(); track group.kind.kind) {
          <details class="kind" [class.grey]="group.risks.length === 0" [open]="group.risks.length > 0">
            <summary>
              <span class="dot" [style.background]="colour(group)"></span>
              <strong>{{ group.kind.title }}</strong>
              <span class="muted">
                · {{ group.kind.checked ? group.risks.length : 'not checked' }} · p.
                {{ group.kind.pages }}</span
              >
            </summary>
            <p class="muted">{{ group.kind.notCheckedBecause ?? group.kind.summary }}</p>
            <ul>
              @for (risk of group.risks; track $index) {
                <li>
                  <a [routerLink]="mapLink()" [queryParams]="{ focus: risk.piece }">Show on the map</a>
                  · {{ machines(risk) }} · {{ details(risk) }}
                </li>
              }
            </ul>
          </details>
        }
      }
      @case ('B') {
        <h2>Pipe design</h2>
        @if (risks().length === 0) {
          <p class="muted">No design risks in this factory's pipes.</p>
        } @else {
          <div class="table-scroll" tabindex="0" role="region" aria-label="Pipe design">
            <table mat-table [dataSource]="risks()" class="output">
              <ng-container matColumnDef="kind">
                <th mat-header-cell *matHeaderCellDef>Design risk</th>
                <td mat-cell *matCellDef="let r">
                  <span class="dot" [style.background]="look(r).colour"></span
                  >{{ kindOf(r)?.title }}
                </td>
              </ng-container>
              <ng-container matColumnDef="numbers">
                <th mat-header-cell *matHeaderCellDef>Numbers</th>
                <td mat-cell *matCellDef="let r">{{ details(r) || '—' }}</td>
              </ng-container>
              <ng-container matColumnDef="machines">
                <th mat-header-cell *matHeaderCellDef>On the network</th>
                <td mat-cell *matCellDef="let r">{{ machines(r) }}</td>
              </ng-container>
              <ng-container matColumnDef="manual">
                <th mat-header-cell *matHeaderCellDef>Manual</th>
                <td mat-cell *matCellDef="let r" [title]="kindOf(r)?.summary ?? ''">
                  p. {{ kindOf(r)?.pages }}
                </td>
              </ng-container>
              <ng-container matColumnDef="where">
                <th mat-header-cell *matHeaderCellDef>Where</th>
                <td mat-cell *matCellDef="let r">
                  <a [routerLink]="mapLink()" [queryParams]="{ focus: r.piece }">Show on the map</a>
                </td>
              </ng-container>
              <tr mat-header-row *matHeaderRowDef="columns"></tr>
              <tr mat-row *matRowDef="let row; columns: columns"></tr>
            </table>
          </div>
        }
      }
      @case ('C') {
        <section class="beside">
          <h3>Pipe design</h3>
          @if (risks().length === 0) {
            <p class="muted">No design risks</p>
          } @else {
            <ul>
              @for (group of withRisks(); track group.kind.kind) {
                <li>
                  <button type="button" class="chip" (click)="toggle(group.kind.kind)">
                    <span class="dot" [style.background]="colour(group)"></span>
                    {{ group.kind.title }} <strong>{{ group.risks.length }}</strong>
                  </button>
                  @if (opened() === group.kind.kind) {
                    <ul class="inner">
                      @for (risk of group.risks; track $index) {
                        <li>
                          <a [routerLink]="mapLink()" [queryParams]="{ focus: risk.piece }"
                            >{{ details(risk) || 'Show' }}</a
                          >
                        </li>
                      }
                    </ul>
                  }
                </li>
              }
            </ul>
          }
        </section>
      }
      @case ('D') {
        <p class="link-line">
          <mat-icon>plumbing</mat-icon>
          @if (risks().length === 0) {
            No design risks in this factory's pipes.
          } @else {
            {{ risks().length }} design risks in this factory's pipes ({{ kindsLine() }}).
            <a [routerLink]="mapLink()" [queryParams]="{ factory: factoryId() }"
              >See them on the map's Pipe design tab</a
            >
          }
        </p>
      }
    }
  `,
  styles: `
    .muted {
      color: var(--mat-sys-on-surface-variant);
    }
    .dot {
      display: inline-block;
      width: 10px;
      height: 10px;
      margin-right: 6px;
      border-radius: 50%;
    }
    .kind {
      margin-bottom: 8px;
    }
    .kind summary {
      cursor: pointer;
    }
    .grey {
      opacity: 0.55;
    }
    .output {
      margin-bottom: 24px;
    }
    .beside {
      padding: 8px 0 12px;
      border-bottom: 1px solid var(--mat-sys-outline-variant);
      h3 {
        margin: 4px 0;
        font: var(--mat-sys-title-small);
      }
      ul {
        display: grid;
        gap: 4px;
        margin: 0;
        padding: 0;
        list-style: none;
      }
      .inner {
        padding-left: 20px;
      }
    }
    .chip {
      all: unset;
      cursor: pointer;
    }
    .link-line {
      display: flex;
      gap: 6px;
      align-items: center;
      flex-wrap: wrap;
    }
  `,
})
export class FactoryDesignRisksPrototype {
  private readonly api = inject(Api);
  private readonly names = inject(CatalogNames);

  readonly id = input.required<string>();
  readonly factoryId = input.required<string>();
  readonly variant = input.required<string>();

  protected readonly columns = ['kind', 'numbers', 'machines', 'manual', 'where'];
  protected readonly opened = signal<string | null>(null);

  private readonly factory = resource({
    params: () => ({ id: this.factoryId() }),
    loader: ({ params }) => this.api.invoke(getFactory, params),
  });
  private readonly report = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getDesignRisks, params),
  });

  // A design risk belongs to the factory when any machine on its network is one of the factory's.
  protected readonly risks = computed(() => {
    const members = new Set((loaded(this.factory)?.machines ?? []).map((m) => m.id));
    return (loaded(this.report)?.risks ?? []).filter((risk) =>
      risk.machines.some((machine) => members.has(machine.id)),
    );
  });
  protected readonly groups = computed<Group[]>(() =>
    (loaded(this.report)?.kinds ?? [])
      .map((kind) => ({ kind, risks: this.risks().filter((r) => r.kind === kind.kind) }))
      .sort((a, b) => this.rank(a) - this.rank(b)),
  );
  protected readonly withRisks = computed(() => this.groups().filter((g) => g.risks.length > 0));
  protected readonly kindsLine = computed(() =>
    this.withRisks()
      .map((g) => `${g.kind.title} ${g.risks.length}`)
      .join(', '),
  );

  protected mapLink(): unknown[] {
    return ['/snapshots', this.id(), 'map'];
  }
  protected kindOf(risk: DesignRiskResponse): DesignRiskKindResponse | undefined {
    return loaded(this.report)?.kinds.find((k) => k.kind === risk.kind);
  }
  protected look(risk: DesignRiskResponse) {
    return designRiskLooks[risk.kind];
  }
  protected colour(group: Group): string {
    return designRiskLooks[group.kind.kind].colour;
  }
  protected machines(risk: DesignRiskResponse): string {
    return machineSummary(risk.machines, (c) => this.names.building(c));
  }
  protected details(risk: DesignRiskResponse): string {
    const placement = risk.placement ? [placementTexts[risk.placement]] : [];
    return [...risk.numbers.map(numberText), ...placement].join(' · ');
  }
  protected toggle(kind: string): void {
    this.opened.update((open) => (open === kind ? null : kind));
  }
  private rank(group: Group): number {
    if (!group.kind.checked) return 2;
    return group.risks.length > 0 ? 0 : 1;
  }
}
