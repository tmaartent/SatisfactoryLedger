import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { kindOf, RiskKind } from './risk-kind';

export interface Risk {
  readonly kind: string;
  readonly sitsAt: string;
}

export interface DesignRisk extends Risk {
  readonly unused: boolean;
  readonly numbers: readonly DesignRiskNumber[];
}

export interface DesignReport<R extends DesignRisk, Order extends string> {
  readonly kinds: readonly RiskKind<R['kind'], Order>[];
  readonly risks: readonly R[];
  readonly notCheckedBecause: string | null;
}

export interface DesignRiskFamily<R extends DesignRisk, Order extends string> {
  readonly named: string;
  readonly orderTitles: Readonly<Record<Order, string>>;
  readonly noneText: string;
  readonly unusedWord: string;
  colourOf(kind: R['kind']): string;
  unusedText(count: number): string;
  placeOf(risk: R): string;
  concernsOf(risk: R): string | null;
}

interface KindGroup<R extends DesignRisk, Order extends string> {
  kind: RiskKind<R['kind'], Order>;
  risks: R[];
}

interface OrderGroup<R extends DesignRisk, Order extends string> {
  order: Order;
  title: string;
  kinds: KindGroup<R, Order>[];
}

export interface DesignListing<R extends DesignRisk, Order extends string> {
  listed: R[];
  nothingListed: string | null;
  unused: number;
  orders: OrderGroup<R, Order>[];
}

export function listedRisks<R extends DesignRisk>(
  report: { readonly risks: readonly R[] },
  showUnused: boolean,
): R[] {
  return report.risks.filter((risk) => showUnused || !risk.unused);
}

export function designListing<R extends DesignRisk, Order extends string>(
  family: DesignRiskFamily<R, Order>,
  report: DesignReport<R, Order>,
  showUnused: boolean,
): DesignListing<R, Order> {
  const listed = listedRisks(report, showUnused);
  const orders: OrderGroup<R, Order>[] = [];
  for (const kind of report.kinds) {
    const risks = listed.filter((risk) => kindOf(report.kinds, risk) === kind);
    const last = orders.at(-1);
    if (last?.order === kind.order) last.kinds.push({ kind, risks });
    else
      orders.push({
        order: kind.order,
        title: family.orderTitles[kind.order],
        kinds: [{ kind, risks }],
      });
  }
  return {
    listed,
    nothingListed: listed.length === 0 ? nothingListedText(family, report) : null,
    unused: report.risks.filter((risk) => risk.unused).length,
    orders,
  };
}

function nothingListedText<R extends DesignRisk, Order extends string>(
  family: DesignRiskFamily<R, Order>,
  { kinds, notCheckedBecause }: DesignReport<R, Order>,
): string | null {
  if (notCheckedBecause !== null) return null;
  const notChecked = kinds.filter((kind) => kind.notCheckedBecause !== null).length;
  if (notChecked === 0) return family.noneText;
  if (notChecked === kinds.length) return 'None of the kinds was checked.';
  const howMany =
    notChecked === 1 ? "1 kind wasn't checked" : `${notChecked} kinds weren't checked`;
  return `Nothing was found in the kinds that were checked. ${howMany}.`;
}

export interface DesignRiskDetails {
  order: string;
  title: string;
  summary: string;
  place: string;
}

export function designRiskDetails<R extends DesignRisk, Order extends string>(
  family: DesignRiskFamily<R, Order>,
  report: DesignReport<R, Order>,
  risk: R,
): DesignRiskDetails {
  const kind = kindOf(report.kinds, risk);
  return {
    order: kind ? family.orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    place: family.placeOf(risk),
  };
}
