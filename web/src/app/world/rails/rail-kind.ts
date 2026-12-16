export interface RailKind<Kind extends string = string, Order extends string = string> {
  kind: Kind;
  title: string;
  summary: string;
  source: string;
  sourceUrl: string;
  order: Order;
  count: number;
}

export function kindOf<Kind extends RailKind>(
  kinds: readonly Kind[],
  risk: { kind: Kind['kind'] },
): Kind | undefined {
  return kinds.find((kind) => kind.kind === risk.kind);
}
