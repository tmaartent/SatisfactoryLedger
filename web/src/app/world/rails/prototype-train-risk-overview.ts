import { Component, computed, input, model, signal } from '@angular/core';

import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskKindResponse } from '../../api/models/train-risk-kind-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { prototypeVariant } from '../../shared/prototype-switcher';
import { trainName } from './train-name';

// PROTOTYPE, throw away: every train risk once, across all trains, when no train is chosen.
// A: worst first. B: by kind, as tables. C: ranked on the map (numbered rings), with a short list.
export const prototypeVariants: Record<string, string> = {
  A: 'Worst first',
  B: 'By kind, tables',
  C: 'Ranked on the map',
};

export function rankedTrainRisks(
  trains: TrainResponse[],
  kinds: TrainRiskKindResponse[],
): TrainRiskResponse[] {
  const seen = new Map<string, TrainRiskResponse>();
  for (const train of trains)
    for (const risk of train.risks)
      seen.set(
        [risk.kind, risk.sitsAt, risk.from?.name, risk.to?.name, ...risk.trains].join('|'),
        risk,
      );
  const order = kinds.map((kind) => kind.kind);
  return [...seen.values()].sort(
    (a, b) => held(b) - held(a) || order.indexOf(a.kind) - order.indexOf(b.kind),
  );
}

export const held = (risk: TrainRiskResponse) => Math.max(risk.trains.length, risk.heldUp.length);

@Component({
  selector: 'app-prototype-train-risk-overview',
  template: `
    <p class="summary">
      <strong>{{ ranked().length }}</strong> risks across
      <strong>{{ trainsWithRisks() }}</strong> trains
      <span class="muted">· choose a train to see only its own</span>
    </p>

    @switch (variant()) {
      @case ('A') {
        <ol class="worst">
          @for (risk of shownA(); track $index) {
            <li [class.picked]="picked() === risk">
              <span class="count" [style.--weight]="held(risk) / most()">{{ held(risk) }}</span>
              <div>
                <div>
                  <strong>{{ titleOf(risk) }}</strong>
                  <button type="button" class="place" (click)="picked.set(risk)">
                    {{ place(risk) }}
                  </button>
                </div>
                <div class="muted small">
                  {{ numbers(risk) }}
                  @if (risk.from && risk.to) {
                    · {{ risk.from.name }} → {{ risk.to.name }}
                  }
                </div>
                <div class="small">{{ names(risk) }}</div>
              </div>
            </li>
          }
        </ol>
        @if (ranked().length > shownA().length) {
          <button type="button" class="more" (click)="all.set(true)">
            Show all {{ ranked().length }}
          </button>
        }
      }
      @case ('B') {
        @for (group of byKind(); track group.kind) {
          <details open>
            <summary>
              <strong>{{ group.title }}</strong>
              <span class="muted">
                · {{ group.risks.length }} places, {{ group.trains }} trains</span
              >
            </summary>
            <table>
              <thead>
                <tr>
                  <th>Trains</th>
                  <th>Where</th>
                  @for (name of group.numberNames; track name) {
                    <th>{{ name }}</th>
                  }
                </tr>
              </thead>
              <tbody>
                @for (risk of group.risks; track $index) {
                  <tr
                    [class.picked]="picked() === risk"
                    (click)="picked.set(risk)"
                    [title]="names(risk)"
                  >
                    <td class="num">{{ held(risk) }}</td>
                    <td>{{ place(risk) }}</td>
                    @for (name of group.numberNames; track name) {
                      <td class="num">{{ numberOf(risk, name) }}</td>
                    }
                  </tr>
                }
              </tbody>
            </table>
          </details>
        }
      }
      @case ('C') {
        <p class="muted small">
          Every risk is a numbered ring on the map, bigger the more trains it holds up. Click a ring
          or a row.
        </p>
        <ol class="ranks">
          @for (risk of ranked().slice(0, 10); track $index; let i = $index) {
            <li [class.picked]="picked() === risk" (click)="picked.set(risk)">
              <span class="rank">{{ i + 1 }}</span>
              <span>{{ held(risk) }} trains</span>
              <span class="muted">{{ shortTitle(risk) }}</span>
            </li>
          }
        </ol>
      }
    }
  `,
  styles: `
    .summary {
      margin: 8px 0;
    }
    .muted {
      color: var(--mat-sys-on-surface-variant);
    }
    .small {
      font: var(--mat-sys-body-small);
    }
    .picked {
      background: var(--mat-sys-surface-container-high);
    }
    .place {
      padding: 0 4px;
      border: none;
      background: none;
      color: var(--mat-sys-primary);
      font: inherit;
      text-decoration: underline dotted;
      cursor: pointer;
    }
    .worst {
      margin: 0;
      padding: 0;
      list-style: none;
      li {
        display: flex;
        gap: 10px;
        padding: 6px 4px;
        border-bottom: 1px solid rgb(128 128 128 / 20%);
      }
    }
    .count {
      flex: none;
      width: 32px;
      height: 32px;
      border-radius: 50%;
      background: color-mix(in srgb, #e53935 calc(var(--weight) * 100%), #78909c);
      color: #fff;
      font-weight: 700;
      line-height: 32px;
      text-align: center;
    }
    .more {
      margin-top: 8px;
    }
    details {
      margin: 8px 0;
    }
    summary {
      cursor: pointer;
    }
    table {
      width: 100%;
      margin-top: 4px;
      border-collapse: collapse;
      font: var(--mat-sys-body-small);
    }
    th {
      text-align: left;
      color: var(--mat-sys-on-surface-variant);
      font-weight: 500;
    }
    td,
    th {
      padding: 3px 6px;
      border-bottom: 1px solid rgb(128 128 128 / 20%);
    }
    tbody tr {
      cursor: pointer;
    }
    .num {
      text-align: right;
    }
    .ranks {
      margin: 0;
      padding: 0;
      list-style: none;
      li {
        display: flex;
        gap: 8px;
        align-items: center;
        padding: 4px;
        cursor: pointer;
      }
    }
    .rank {
      width: 22px;
      height: 22px;
      border: 2px solid #ffeb3b;
      border-radius: 50%;
      font-weight: 700;
      line-height: 22px;
      text-align: center;
    }
  `,
})
export class PrototypeTrainRiskOverview {
  readonly trains = input.required<TrainResponse[]>();
  readonly riskKinds = input<TrainRiskKindResponse[]>([]);
  readonly picked = model<TrainRiskResponse | null>(null);

  protected readonly variant = prototypeVariant;
  protected readonly held = held;
  protected readonly all = signal(false);

  protected readonly ranked = computed(() => rankedTrainRisks(this.trains(), this.riskKinds()));
  protected readonly shownA = computed(() =>
    this.all() ? this.ranked() : this.ranked().slice(0, 15),
  );
  protected readonly most = computed(() => Math.max(1, ...this.ranked().map(held)));
  protected readonly trainsWithRisks = computed(
    () => this.trains().filter((train) => train.riskCount > 0).length,
  );

  protected readonly byKind = computed(() =>
    this.riskKinds()
      .map((kind) => {
        const risks = this.ranked().filter((risk) => risk.kind === kind.kind);
        return {
          kind: kind.kind,
          title: kind.title,
          risks,
          trains: new Set(risks.flatMap((risk) => risk.trains)).size,
          numberNames: [
            ...new Set(
              risks.flatMap((risk) =>
                risk.numbers.filter((n) => n.unit !== 'pieces').map((n) => n.name),
              ),
            ),
          ],
        };
      })
      .filter((group) => group.risks.length > 0),
  );

  protected titleOf(risk: TrainRiskResponse): string {
    return this.riskKinds().find((kind) => kind.kind === risk.kind)?.title ?? risk.kind;
  }

  protected shortTitle(risk: TrainRiskResponse): string {
    return `${this.titleOf(risk)} · ${this.place(risk)}`;
  }

  protected place(risk: TrainRiskResponse): string {
    if (!risk.position) return risk.site;
    const at = (metres: number) => Math.round(metres).toLocaleString('en-US');
    return `${risk.site === 'signal' ? 'Signal' : risk.site === 'station' ? 'Station' : risk.site === 'blocks' ? 'Blocks' : 'Train'} at ${at(risk.position.x)}, ${at(risk.position.y)}`;
  }

  protected numbers(risk: TrainRiskResponse): string {
    return risk.numbers
      .filter((number) => number.unit !== 'pieces')
      .map((number) => `${number.name}: ${Math.round(number.value)} ${number.unit}`)
      .join(' · ');
  }

  protected numberOf(risk: TrainRiskResponse, name: string): string {
    const number = risk.numbers.find((n) => n.name === name);
    return number ? `${Math.round(number.value)} ${number.unit}` : '';
  }

  protected names(risk: TrainRiskResponse): string {
    const ids = risk.heldUp.length > 0 ? risk.heldUp : risk.trains;
    return ids
      .map((id) => this.trains().find((train) => train.id === id))
      .map((train) => (train ? trainName(train.name) : '?'))
      .join(', ');
  }
}
