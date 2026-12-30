// PROTOTYPE (#565), throwaway: the power of a snapshot from a file made outside the repo (the owner's own world). Never merged.
export interface Use { n: number; now: number; all: number; peak: number }
export interface NamedUse extends Use { id?: string; name: string }
export interface Plant { name: string; n: number; mnow: number; mall: number; still: number }
export interface Totals {
  now: number; all: number; peak: number; makeNow: number; makeAll: number;
  boost: number; boostNow: number; boostAll: number; gens: number; still: number; standby: number;
}
export interface Described extends Totals {
  factories: NamedUse[]; others: NamedUse[]; plants: Plant[];
  batteries: { n: number; store: number; cap: number } | null;
}
export interface Grid extends Described { id: number; name: string; parts: number[] }
export interface Part extends Described { id: number; grid: number }
export interface PowerSwitch {
  id: string; name: string; priority: number; kind: 'priority' | 'plain'; on: boolean;
  x: number; y: number; a: number | null; b: number | null; grid: number; round?: boolean;
  cut: ({ parts: number[] } & Described) | null;
}
export interface Point {
  id: string; name: string; k: 'user' | 'gen' | 'aug' | 'battery'; x: number; y: number; part: number;
  now: number; all?: number; peak?: number; fac?: string | null; make?: number; makeAll?: number; store?: number;
}
export interface FactoryPower {
  name: string; now: number; all: number; peak: number; standby: number; makeNow: number; makeAll: number;
  grids: ({ grid: number } & Use)[]; kinds: NamedUse[]; parts: number[];
}
export interface Power {
  grids: Grid[]; parts: Part[]; switches: PowerSwitch[]; factories: Record<string, FactoryPower>;
  wires: [number, number, number, number, number][]; points: Point[]; poles: [number, number, number, number][];
  joins: [number, number][]; noPower: boolean;
}
export type Variant = 'A' | 'B' | 'C';
export const Variants: { key: Variant; name: string }[] = [
  { key: 'A', name: 'Grids first' },
  { key: 'B', name: 'Behind the switches' },
  { key: 'C', name: 'Where it is used' },
];
export const variantOf = (key: string | undefined): Variant =>
  Variants.find((v) => v.key === key)?.key ?? 'A';

export async function loadPower(session: string): Promise<Power | null> {
  const answer = await fetch(`/prototype-power/${encodeURIComponent(session)}.json`);
  if (!answer.ok || !answer.headers.get('content-type')?.includes('json')) return null;
  return (await answer.json()) as Power;
}

export function watts(megawatts: number): string {
  const size = Math.abs(megawatts);
  if (size >= 1000) return `${(megawatts / 1000).toFixed(size >= 100_000 ? 0 : 1)} GW`;
  return `${size > 0 && size < 10 ? megawatts.toFixed(1) : Math.round(megawatts)} MW`;
}

export const switchName = (s: PowerSwitch): string => s.name || 'Power switch without a name';

export interface Side { parts: number[]; now: number; all: number; makeNow: number }

/** The grids a grid falls into with these switches off, the one that makes the most first. */
export function sidesWithout(power: Power, grid: Grid, off: ReadonlySet<string>): Side[] {
  const next = new Map<number, number[]>(grid.parts.map((part) => [part, []]));
  const join = (a: number | null, b: number | null) => {
    if (a === null || b === null || !next.has(a) || !next.has(b)) return;
    next.get(a)!.push(b);
    next.get(b)!.push(a);
  };
  for (const s of power.switches) if (s.on && !off.has(s.id)) join(s.a, s.b);
  for (const [a, b] of power.joins) join(a, b);
  const seen = new Set<number>();
  const sides: Side[] = [];
  for (const start of grid.parts) {
    if (seen.has(start)) continue;
    seen.add(start);
    const parts = [start];
    for (const part of parts)
      for (const other of next.get(part)!)
        if (!seen.has(other)) {
          seen.add(other);
          parts.push(other);
        }
    const held = parts.map((part) => power.parts[part]);
    const sum = (of: (part: Part) => number) => held.reduce((total, part) => total + of(part), 0);
    sides.push({
      parts,
      now: sum((p) => p.now),
      all: sum((p) => p.all),
      makeNow: sum((p) => p.makeNow - p.boostNow) * (1 + sum((p) => p.boost)),
    });
  }
  return sides.sort((a, b) => b.makeNow - a.makeNow || b.now - a.now);
}
