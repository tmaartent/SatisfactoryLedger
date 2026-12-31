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
export interface Grid extends Described { id: number; name: string; mostly: string; gone: boolean; parts: number[] }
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
  return named(withoutDropPods((await answer.json()) as Power));
}

const Pod = 'Drop Pod';
/** The owner, #565: drop pods are left out completely, as power users and as grids of their own. */
function withoutDropPods(power: Power): Power {
  for (const held of [...power.grids, ...power.parts, ...power.switches.flatMap((s) => (s.cut ? [s.cut] : []))]) {
    for (const pod of held.others.filter((o) => o.name === Pod)) held.now -= pod.now;
    held.others = held.others.filter((o) => o.name !== Pod);
    held.factories.sort((a, b) => b.now - a.now);
    held.others.sort((a, b) => b.now - a.now);
    held.plants.sort((a, b) => b.mnow - a.mnow);
  }
  for (const g of power.grids) g.gone = !g.others.length && !g.factories.length && !g.plants.length && !g.batteries;
  const gone = (part: number) => power.grids[power.parts[part].grid].gone;
  power.points = power.points.filter((p) => p.name !== Pod && !gone(p.part));
  power.wires = power.wires.filter((w) => !gone(w[4]));
  power.poles = power.poles.filter((p) => !gone(p[2]));
  return power;
}

const Kinds: [string, string][] = [['Nuclear', 'Nuclear'], ['Fuel', 'Fuel'], ['Coal', 'Coal'], ['Biomass', 'Biomass'], ['Geothermal', 'Geothermal']];
/** Named after the kind of generator that makes the most now; without power, after what's on it. */
function named(power: Power): Power {
  const seen = new Map<string, number>();
  for (const g of power.grids.filter((one) => !one.gone)) {
    const makes = g.plants.filter((p) => p.name !== 'Alien Power Augmenter');
    const by = (p: Plant) => (g.makeNow > 0 ? p.mnow : p.mall);
    const top = [...makes].sort((a, b) => by(b) - by(a))[0];
    const users = [...g.others, ...g.factories].reduce((sum, o) => sum + o.n, 0);
    const name = top
      ? `${Kinds.find(([has]) => top.name.startsWith(has))?.[1] ?? top.name} grid`
      : (g.others[0] ?? g.factories[0])?.name ?? 'Batteries';
    seen.set(name, (seen.get(name) ?? 0) + 1);
    g.name = seen.get(name)! > 1 ? (top ? `${name} ${seen.get(name)}` : `${name} (${seen.get(name)})`) : name;
    g.mostly = top
      ? g.factories[0] ? `mostly ${g.factories[0].name}` : g.others.map((o) => `${o.n > 1 ? `${o.n} × ` : ''}${o.name}`).slice(0, 2).join(', ')
      : users > 1 ? `${users} power users` : '';
  }
  return power;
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
