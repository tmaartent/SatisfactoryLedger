import { RailDesignRiskKind } from '../../api/models/rail-design-risk-kind';
import { RailDesignRiskOrder } from '../../api/models/rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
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
