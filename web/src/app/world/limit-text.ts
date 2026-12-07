import { MachineFinding } from '../api/models/machine-finding';

export type LimitFacts = Pick<MachineFinding, 'limit' | 'limitingItem'> &
  Partial<Pick<MachineFinding, 'starvedOf' | 'blockedOn' | 'onStock' | 'stockMinutes'>>;

function share(fraction: number): string {
  return `${Math.min(99, Math.floor(fraction * 100))}%`;
}

export interface LimitItem {
  item: string | null;
  share: string | null;
}

export interface LimitParts {
  before: string;
  items: LimitItem[];
  after: string;
}

function worstFirst(shares: Record<string, number>): LimitItem[] {
  return Object.entries(shares)
    .sort(([, a], [, b]) => a - b)
    .map(([item, fraction]) => ({ item, share: share(fraction) }));
}

const one = (item: string | null | undefined): LimitItem[] => [{ item: item ?? null, share: null }];

export function limitParts(finding: LimitFacts): LimitParts {
  switch (finding.limit) {
    case 'starved':
      return finding.starvedOf && Object.keys(finding.starvedOf).length > 0
        ? { before: 'Not enough ', items: worstFirst(finding.starvedOf), after: '' }
        : { before: 'Not enough ', items: one(finding.limitingItem), after: '' };
    case 'outputBlocked':
      return finding.blockedOn && Object.keys(finding.blockedOn).length > 0
        ? { before: "Can't all leave: ", items: worstFirst(finding.blockedOn), after: '' }
        : { before: '', items: one(finding.limitingItem), after: " can't leave" };
    case 'noRecipe':
      return { before: 'No recipe set', items: [], after: '' };
    default:
      return finding.onStock
        ? {
            before: 'On stock: ',
            items: one(finding.onStock),
            after: `, lasts ${Math.round(finding.stockMinutes ?? 0)} min`,
          }
        : { before: '', items: [], after: '' };
  }
}

export function limitText(
  finding: LimitFacts,
  name: (item: string | null | undefined) => string,
): string {
  const { before, items, after } = limitParts(finding);
  return (
    before +
    items.map(({ item, share }) => (share ? `${name(item)} (${share})` : name(item))).join(', ') +
    after
  );
}
