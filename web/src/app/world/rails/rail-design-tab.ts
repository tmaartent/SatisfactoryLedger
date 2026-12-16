import { Component, computed, input, model, signal } from '@angular/core';

import { RailDesignRiskKind } from '../../api/models/rail-design-risk-kind';
import { RailDesignRiskOrder } from '../../api/models/rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailRiskSite } from '../../api/models/rail-risk-site';
import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { RailKind, kindOf } from './rail-kind';
import { trainName } from './train-name';

type RailDesignKind = RailKind<RailDesignRiskKind, RailDesignRiskOrder>;

export const railDesignColours: Record<RailDesignRiskKind, string> = {
  noExitSignal: '#b71c1c',
  signalLoopsIntoItself: '#d81b60',
  mixedEntrySignals: '#8e24aa',
  stationInAPathBlock: '#5e35b1',
  signalOnNoTrack: '#6d4c41',
  deadEnd: '#e53935',
  trackEndsNotJoined: '#fb8c00',
  stationReachedOnlyBackwards: '#c0ca33',
  twoWayTrackSignalledOneWay: '#1e88e5',
  junctionGuardedByBlockSignals: '#00897b',
  deadEndStation: '#3949ab',
  twoWayTrackSplitIntoBlocks: '#f4511e',
  ringOfBlocks: '#00acc1',
  pathSignalWhereABlockSignalWouldDo: '#757575',
};

const orderTitles: Record<RailDesignRiskOrder, string> = {
  stopsTrains: 'Stops trains',
  canLockOrCollide: 'Can lock or collide',
  minor: 'Minor',
};

const siteTitles: Record<RailRiskSite, string> = {
  trackEnd: 'Track end',
  signal: 'Signal',
  block: 'Block',
  stretch: 'Stretch',
  station: 'Train station',
};

interface KindGroup {
  kind: RailDesignKind;
  risks: RailDesignRiskResponse[];
}

interface OrderGroup {
  order: RailDesignRiskOrder;
  title: string;
  kinds: KindGroup[];
}

@Component({
  selector: 'app-rail-design-tab',
  templateUrl: './rail-design-tab.html',
  styleUrl: './rail-design-tab.scss',
})
export class RailDesignTab {
  readonly report = input.required<RailDesignRisksResponse>();
  readonly picked = model<RailDesignRiskResponse | null>(null);

  protected readonly showUnused = signal(false);
  protected readonly hidden = computed(
    () => this.report().risks.filter((risk) => risk.unused).length,
  );
  protected readonly shown = computed(() =>
    this.report().risks.filter((risk) => this.showUnused() || !risk.unused),
  );

  protected readonly orders = computed<OrderGroup[]>(() => {
    const groups: OrderGroup[] = [];
    for (const kind of this.report().kinds) {
      const risks = this.shown().filter((risk) => kindOf(this.report().kinds, risk) === kind);
      const last = groups.at(-1);
      if (last?.order === kind.order) last.kinds.push({ kind, risks });
      else
        groups.push({
          order: kind.order,
          title: orderTitles[kind.order],
          kinds: [{ kind, risks }],
        });
    }
    return groups;
  });

  protected toggleUnused(): void {
    this.showUnused.update((shown) => !shown);
    const picked = this.picked();
    if (picked && !this.shown().includes(picked)) this.picked.set(null);
  }

  protected colourOf(kind: RailDesignRiskKind): string {
    return railDesignColours[kind];
  }

  protected place(risk: RailDesignRiskResponse): string {
    const blocks = risk.numbers.find((number) => number.name === 'blocks')?.value;
    const site =
      risk.kind === 'ringOfBlocks' && blocks !== undefined
        ? `Ring of ${blocks} blocks`
        : siteTitles[risk.site];
    if (!risk.position) return `${site}, place not known (on no track the save still holds)`;
    const at = (metres: number) => Math.round(metres).toLocaleString('en-US');
    return `${site} at ${at(risk.position.x)}, ${at(risk.position.y)}`;
  }

  protected numberText(number: DesignRiskNumber): string {
    const value = number.value.toLocaleString('en-US', { maximumFractionDigits: 1 });
    if (number.unit === 'piece') return `${value} ${number.name.replace(/s$/, '')}`;
    if (number.unit === 'pieces') return `${value} ${number.name}`;
    return `${number.name}: ${value} ${number.unit}`;
  }

  protected trainNames(risk: RailDesignRiskResponse): string {
    return risk.trains.map(trainName).join(', ');
  }
}
