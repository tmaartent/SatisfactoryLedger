import { computed, linkedSignal, signal, Signal, WritableSignal } from '@angular/core';

import { RailDesignRiskKind } from '../../api/models/rail-design-risk-kind';
import { RailDesignRiskOrder } from '../../api/models/rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailRiskSite } from '../../api/models/rail-risk-site';
import { place } from './place';
import { RailKind, kindOf } from './rail-kind';

type RailDesignKind = RailKind<RailDesignRiskKind, RailDesignRiskOrder>;

interface RailDesignKindGroup {
  kind: RailDesignKind;
  risks: RailDesignRiskResponse[];
}

interface RailDesignOrderGroup {
  order: RailDesignRiskOrder;
  title: string;
  kinds: RailDesignKindGroup[];
}

export interface RailDesignListing {
  listed: RailDesignRiskResponse[];
  unused: number;
  orders: RailDesignOrderGroup[];
}

const orderTitles: Record<RailDesignRiskOrder, string> = {
  stopsTrains: 'Stops trains',
  canLockOrCollide: 'Can lock or collide',
  minor: 'Minor',
};

export function railDesignListing(
  report: RailDesignRisksResponse,
  showUnused: boolean,
): RailDesignListing {
  const listed = report.risks.filter((risk) => showUnused || !risk.unused);
  const orders: RailDesignOrderGroup[] = [];
  for (const kind of report.kinds) {
    const risks = listed.filter((risk) => kindOf(report.kinds, risk) === kind);
    const last = orders.at(-1);
    if (last?.order === kind.order) last.kinds.push({ kind, risks });
    else
      orders.push({ order: kind.order, title: orderTitles[kind.order], kinds: [{ kind, risks }] });
  }
  return { listed, unused: report.risks.filter((risk) => risk.unused).length, orders };
}

const siteTitles: Record<RailRiskSite, string> = {
  trackEnd: 'Track end',
  signal: 'Signal',
  block: 'Block',
  stretch: 'Stretch',
  station: 'Train station',
};

export function railDesignPlace(risk: RailDesignRiskResponse): string {
  return place(siteTitles[risk.site], risk.position);
}

export interface RailDesignDetails {
  order: string;
  title: string;
  summary: string;
  place: string;
}

export function railDesignDetails(
  report: RailDesignRisksResponse,
  risk: RailDesignRiskResponse,
): RailDesignDetails {
  const kind = kindOf(report.kinds, risk);
  return {
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    place: railDesignPlace(risk),
  };
}

export interface RailDesignChoice {
  readonly listed: Signal<RailDesignRiskResponse[]>;
  readonly showUnused: WritableSignal<boolean>;
  readonly picked: WritableSignal<RailDesignRiskResponse | null>;
}

export function railDesignChoice(
  report: () => RailDesignRisksResponse | undefined,
): RailDesignChoice {
  const showUnused = signal(false);
  const listing = computed(() => {
    const shown = report();
    const unused = showUnused();
    return {
      report: shown,
      showUnused: unused,
      listed: shown ? railDesignListing(shown, unused).listed : [],
    };
  });
  const picked = linkedSignal<
    {
      report: RailDesignRisksResponse | undefined;
      showUnused: boolean;
      listed: RailDesignRiskResponse[];
    },
    RailDesignRiskResponse | null
  >({
    source: listing,
    computation: (listing, previous) =>
      previous?.value &&
      previous.source.report === listing.report &&
      previous.source.showUnused !== listing.showUnused &&
      listing.listed.includes(previous.value)
        ? previous.value
        : null,
  });
  return { listed: computed(() => listing().listed), showUnused, picked };
}
