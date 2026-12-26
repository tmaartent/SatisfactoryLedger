import { RiskKind } from './risk-kind';

export interface RowWithRisks {
  readonly name: string;
  readonly risks: readonly { readonly kind: string }[];
  readonly error?: string | null;
}

export function risksFirst<Row extends RowWithRisks>(
  rows: readonly Row[],
  kinds: readonly RiskKind[],
): Row[] {
  const groupOf = ({ risks, error }: Row): number => {
    const first = kinds.findIndex(({ kind }) => risks.some((risk) => risk.kind === kind));
    if (first >= 0) return first;
    return error ? kinds.length : kinds.length + 1;
  };
  return rows
    .map((row) => ({ row, group: groupOf(row) }))
    .sort((a, b) => a.group - b.group || byName(a.row, b.row))
    .map(({ row }) => row);
}

const byName = (a: RowWithRisks, b: RowWithRisks): number =>
  Number(!a.name) - Number(!b.name) || a.name.localeCompare(b.name);
