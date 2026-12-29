// PROTOTYPE #535, throwaway: foundations and floors in 3D. The owner chose D (solid slabs + lift panel) from the three variants on the 3D page, switchable via ?variant=:
// A solid slabs + a slider with two handles, B see-through slabs + a lift panel, C only the lowest slab solid + a switch per floor.
import { computed, effect, resource, signal, Signal, untracked } from '@angular/core';
import * as THREE from 'three';

import { FootprintDocument } from '../../api/models/footprint-document';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { Position } from '../../shared/display';
import { emptyGroup } from '../stage/stage';
import { Area, fromAbove, middleOf, sampleCurve3d, toScene } from './area-model';
import { OutlinedFactory, outlineColours, TracedFactory } from './factory-outlines';
import { SceneLayer } from './layers-in-the-scene';

export type Look = 'solid' | 'glass' | 'outline' | 'dollhouse';
export const foundationVariants = [
  { key: 'D', name: 'solid, lift panel' },
  { key: 'A', name: 'solid, two handles' },
  { key: 'B', name: 'see-through, lift panel' },
  { key: 'C', name: 'open dollhouse, switches' },
];
const looksOf: Record<string, Look> = { D: 'solid', A: 'solid', B: 'glass', C: 'dollhouse' };
export const looks: { key: Look; name: string }[] = [
  { key: 'solid', name: 'Solid' },
  { key: 'glass', name: 'See-through' },
  { key: 'outline', name: 'Outline only' },
  { key: 'dollhouse', name: 'Lowest solid, rest outlined' },
];

// x, y, z, yaw, half x, half y, half z, kind (0 flat, 1 slope, 2 tilted), slab (-1 none), shape (`shapes`, 1 round), and a tilted piece's quaternion
export type Piece = number[];
export interface Data {
  pieces: Piece[];
  liesOn: Record<string, number>;
}
interface Rect {
  x: number;
  y: number;
  yaw: number;
  hx: number;
  hy: number;
}
export interface Floor {
  index: number;
  top: number;
  underside: number;
  roof: boolean;
  slabs: number;
  machines: number;
  why: string;
}
export interface FloorsShown {
  low: number;
  high: number;
  shows(metres: number): boolean;
}

const cell = 1200;
const coverage = 200;
const key = (x: number, y: number) => `${Math.floor(x / cell)}:${Math.floor(y / cell)}`;
const rectOf = (p: Piece): Rect => ({ x: p[0], y: p[1], yaw: p[3], hx: p[4], hy: p[5] });
const topOf = (p: Piece) => p[2] + p[6];

function local(r: Rect, x: number, y: number): [number, number] {
  const [c, s, dx, dy] = [Math.cos(r.yaw), Math.sin(r.yaw), x - r.x, y - r.y];
  return [dx * c + dy * s, dy * c - dx * s];
}
function within(r: Rect, x: number, y: number, spare = 0): boolean {
  const [a, b] = local(r, x, y);
  return Math.abs(a) <= r.hx + spare && Math.abs(b) <= r.hy + spare;
}
function overlap(p: Rect, q: Rect): boolean {
  const turned = [Math.abs(Math.cos(p.yaw - q.yaw)), Math.abs(Math.sin(p.yaw - q.yaw))];
  const free = (a: Rect, b: Rect) => {
    const [x, y] = local(a, b.x, b.y);
    return Math.max(
      Math.abs(x) - a.hx - b.hx * turned[0] - b.hy * turned[1],
      Math.abs(y) - a.hy - b.hx * turned[1] - b.hy * turned[0],
    );
  };
  return Math.max(free(p, q), free(q, p)) < -5;
}

export class Slabs {
  readonly pieces: Piece[];
  readonly bySlab = new Map<number, Piece[]>();
  private readonly grid = new Map<string, Piece[]>();
  private readonly on = new Map<number, Map<string, number>>();
  private readonly below = new Map<number, Set<string>>();
  private readonly owners = new Map<number, string | null>();

  constructor(
    private readonly data: Data,
    readonly world: WorldMapResponse,
    readonly factories: readonly TracedFactory[],
  ) {
    this.pieces = data.pieces;
    for (const piece of data.pieces) {
      if (piece[7] !== 0) continue;
      const k = key(piece[0], piece[1]);
      this.grid.set(k, [...(this.grid.get(k) ?? []), piece]);
      const slab = this.bySlab.get(piece[8]);
      if (slab) slab.push(piece);
      else this.bySlab.set(piece[8], [piece]);
    }
    for (const factory of factories)
      for (const { rect, z } of this.machinesOf(factory))
        for (const piece of this.near(rect.x, rect.y, Math.hypot(rect.hx, rect.hy))) {
          const up = topOf(piece) - z;
          if (up < -5 || !overlap(rect, rectOf(piece))) continue;
          if (up <= 5) {
            const on = this.on.get(piece[8]) ?? new Map<string, number>();
            on.set(factory.factoryId, (on.get(factory.factoryId) ?? 0) + 1);
            this.on.set(piece[8], on);
          } else
            this.below.set(
              piece[8],
              (this.below.get(piece[8]) ?? new Set()).add(factory.factoryId),
            );
        }
  }

  top(slab: number): number {
    return Math.max(...(this.bySlab.get(slab) ?? []).slice(0, 1).map(topOf));
  }
  underside(slab: number): number {
    return Math.min(...(this.bySlab.get(slab) ?? []).slice(0, 500).map((p) => p[2] - p[6]));
  }

  near(x: number, y: number, reach = 0): Piece[] {
    const found: Piece[] = [];
    const steps = 1 + Math.ceil(reach / cell);
    for (let a = -steps; a <= steps; a++)
      for (let b = -steps; b <= steps; b++)
        found.push(...(this.grid.get(key(x + a * cell, y + b * cell)) ?? []));
    return found;
  }

  machinesOf(factory: TracedFactory): { id: string; rect: Rect; z: number }[] {
    const members = new Set(factory.machines.map((machine) => machine.id));
    const footprints = new Map(
      this.world.footprints.map((f): [string, FootprintDocument] => [f.id, f]),
    );
    return [...this.world.machines, ...this.world.consumers]
      .filter((machine) => members.has(machine.id))
      .map((machine) => {
        const f = footprints.get(machine.className) ?? { minX: -200, maxX: 200, minY: -200, maxY: 200 };
        const yaw = (machine.yaw * Math.PI) / 180;
        const [mx, my] = [(f.minX + f.maxX) / 2, (f.minY + f.maxY) / 2];
        return {
          id: machine.id,
          z: machine.position.z,
          rect: {
            x: machine.position.x + mx * Math.cos(yaw) - my * Math.sin(yaw),
            y: machine.position.y + mx * Math.sin(yaw) + my * Math.cos(yaw),
            yaw,
            hx: (f.maxX - f.minX) / 2,
            hy: (f.maxY - f.minY) / 2,
          },
        };
      });
  }

  machinesOn(slab: number): ReadonlyMap<string, number> {
    return this.on.get(slab) ?? new Map();
  }

  // BR-W15
  ownerOf(slab: number): string | null {
    const known = this.owners.get(slab);
    if (known !== undefined) return known;
    this.owners.set(slab, null);
    const on = [...this.machinesOn(slab).keys()];
    const below = this.below.get(slab) ?? new Set<string>();
    const over = this.data.liesOn[slab];
    let owner: string | null = null;
    if (on.length === 0 && over !== undefined) owner = this.ownerOf(over);
    else if (on.length === 0) owner = below.size === 1 ? [...below][0] : null;
    else if (on.length === 1) owner = below.has(on[0]) ? on[0] : null;
    this.owners.set(slab, owner);
    return owner;
  }

  inside(area: Area): Piece[] {
    return this.pieces.filter(
      ([x, y, z]) =>
        x >= area.x0 && x <= area.x1 && y >= area.y0 && y <= area.y1 &&
        (area.z0 === undefined || z >= area.z0) && (area.z1 === undefined || z <= area.z1),
    );
  }
}

export interface Found {
  floors: Floor[];
  stopOf(slab: number): number;
  roleOf(slab: number): string;
}

// BR-W16
export function floorsOf(
  slabs: Slabs,
  factory: TracedFactory,
  connected: ReadonlySet<string>,
  area: Area,
  share: number,
  apart: number,
): Found {
  const machines = slabs.machinesOf(factory);
  const hull = fromAbove(
    machines.flatMap(({ rect: r }) =>
      [[-1, -1], [-1, 1], [1, -1], [1, 1]].map(([a, b]): Position => ({
        x: r.x + a * r.hx * Math.cos(r.yaw) - b * r.hy * Math.sin(r.yaw),
        y: r.y + a * r.hx * Math.sin(r.yaw) + b * r.hy * Math.cos(r.yaw),
        z: 0,
      })),
    ),
  );
  const inHull = (x: number, y: number) =>
    hull.every((a, i) => {
      const b = hull[(i + 1) % hull.length];
      return (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x) >= -1;
    });
  const cells = new Map<number, Set<string>>();
  const stack = new Map<string, { slab: number; top: number }[]>();
  for (const piece of slabs.inside(area)) {
    if (piece[7] !== 0) continue;
    const rect = rectOf(piece);
    const reach = Math.hypot(rect.hx, rect.hy);
    for (let i = Math.floor((rect.x - reach) / coverage); i <= (rect.x + reach) / coverage; i++)
      for (let j = Math.floor((rect.y - reach) / coverage); j <= (rect.y + reach) / coverage; j++) {
        const [x, y] = [(i + 0.5) * coverage, (j + 0.5) * coverage];
        if (!within(rect, x, y) || !inHull(x, y)) continue;
        const at = `${i}:${j}`;
        const mine = cells.get(piece[8]) ?? new Set<string>();
        if (mine.has(at)) continue;
        cells.set(piece[8], mine.add(at));
        const here = stack.get(at) ?? [];
        here.push({ slab: piece[8], top: topOf(piece) });
        stack.set(at, here);
      }
  }
  const used = new Set<number>();
  for (const slab of cells.keys()) if (slabs.machinesOn(slab).has(factory.factoryId)) used.add(slab);
  const points = [
    ...slabs.world.conveyors.filter((c) => connected.has(c.id)).flatMap((c) => sampleCurve3d(c.curve)),
    ...slabs.world.logistics.filter((l) => connected.has(l.id)).map((l) => l.position),
  ];
  for (const { x, y, z } of points) {
    const under = (stack.get(`${Math.floor(x / coverage)}:${Math.floor(y / coverage)}`) ?? [])
      .filter(({ top }) => top <= z + 5 && z - top < 300)
      .sort((a, b) => b.top - a.top)[0];
    if (under) used.add(under.slab);
  }
  const wide = (slab: number) => {
    const pieces = slabs.bySlab.get(slab) ?? [];
    const first = rectOf(pieces[0]);
    const [xs, ys] = [0, 1].map((axis) =>
      pieces.slice(0, 2000).map((p) => local(first, p[0], p[1])[axis]),
    );
    const across = (at: number[], half: number) =>
      at.reduce((a, b) => Math.max(a, b)) - at.reduce((a, b) => Math.min(a, b)) + 2 * half;
    return Math.min(across(xs, first.hx), across(ys, first.hy)) > 805;
  };
  const all = [...cells.keys()].map((slab) => ({
    slab,
    top: slabs.top(slab),
    cells: cells.get(slab)!,
    wide: wide(slab),
    used: used.has(slab),
  }));
  const roles = new Map<number, string>();
  const starters: typeof all = [];
  for (const s of all) {
    if (!s.used) {
      roles.set(s.slab, s.wide ? 'empty' : 'one foundation wide');
      continue;
    }
    if (!s.wide) {
      roles.set(s.slab, 'one foundation wide');
      continue;
    }
    const together = new Set<string>();
    for (const t of all)
      if (t.wide && Math.abs(t.top - s.top) < apart) t.cells.forEach((c) => together.add(c));
    let biggest = 0;
    for (const t of all)
      if (t.top >= s.top + apart && t.cells.size > biggest && [...s.cells].some((c) => t.cells.has(c)))
        biggest = t.cells.size;
    const part = biggest === 0 ? Infinity : together.size / biggest;
    if (part < share) roles.set(s.slab, `subfloor (${Math.round(part * 100)}% of a slab above)`);
    else {
      roles.set(
        s.slab,
        biggest === 0 ? 'floor (nothing above)' : `floor (${Math.round(part * 100)}% of the biggest above)`,
      );
      starters.push(s);
    }
  }
  starters.sort((a, b) => a.top - b.top);
  const floors: Floor[] = [];
  for (const s of starters) {
    const last = floors.at(-1);
    if (last && s.top < last.top + apart) last.slabs++;
    else
      floors.push({
        index: floors.length,
        top: s.top,
        underside: slabs.underside(s.slab),
        roof: false,
        slabs: 1,
        machines: 0,
        why: roles.get(s.slab)!,
      });
  }
  const byHeight = (z: number) => {
    let at = 0;
    for (const floor of floors) if (!floor.roof && floor.top <= z + 5) at = floor.index;
    return at;
  };
  for (const { z } of machines) if (floors.length) floors[byHeight(z)].machines++;
  const last = floors.at(-1);
  const roof = all.filter((s) => last && !s.used && s.wide && s.top > last.top + 5);
  if (last && roof.length)
    floors.push({
      index: floors.length,
      top: Math.min(...roof.map((s) => s.top)),
      underside: Math.min(...roof.map((s) => slabs.underside(s.slab))),
      roof: true,
      slabs: roof.length,
      machines: 0,
      why: 'empty, above the last floor',
    });
  const empty = new Set(all.filter((s) => !s.used && s.wide).map((s) => s.slab));
  return {
    floors,
    stopOf: (slab) => {
      const top = slabs.top(slab);
      if (empty.has(slab))
        return floors.find((f) => f.roof || f.top >= top - 5)?.index ?? floors.length - 1;
      return byHeight(slabs.underside(slab) + 5 > (floors[0]?.top ?? 0) && !used.has(slab) ? slabs.underside(slab) : top);
    },
    roleOf: (slab) => roles.get(slab) ?? 'beside the factory',
  };
}

interface View {
  variant: Signal<string>;
  id: () => string;
  world: () => WorldMapResponse | undefined;
  factories: () => readonly TracedFactory[] | undefined;
  factory: () => string | undefined;
  connected: () => ReadonlySet<string> | null;
  area: () => Area;
  cutOff: () => number | null;
  areaClips: THREE.Plane[];
  show(floors: FloorsShown | null): void;
}

export function foundationsPrototype(view: View) {
  const data = resource({
    params: () => ({ id: view.id() }),
    loader: async ({ params }): Promise<Data | null> => {
      const answer = await fetch(`/prototype-foundations/${params.id}.json`);
      return answer.headers.get('content-type')?.includes('json') ? answer.json() : null;
    },
  });
  const look = signal<Look>('solid');
  effect(() => look.set(looksOf[view.variant()] ?? 'solid'));
  const share = signal(75);
  const apart = signal(4);
  const others = signal(true);
  const took = signal('');

  const slabs = computed(() => {
    const [pieces, world, factories] = [data.hasValue() ? data.value() : null, view.world(), view.factories()];
    return pieces && world && factories ? new Slabs(pieces, world, factories) : null;
  });
  effect(() => Object.assign(window, { foundationsPrototype: { slabs: slabs(), floorsOf } }));
  const traced = computed(() => view.factories()?.find((f) => f.factoryId === view.factory()));
  const found = computed<Found | null>(() => {
    const [all, factory, connected] = [slabs(), traced(), view.connected()];
    return all && factory && connected
      ? floorsOf(all, factory, connected, view.area(), share() / 100, apart() * 100)
      : null;
  });
  const floors = computed(() => found()?.floors ?? []);
  const hasFloors = computed(() => floors().filter((floor) => !floor.roof).length >= 2);
  const shown = signal<ReadonlySet<number>>(new Set());
  effect(() => shown.set(new Set(floors().map((floor) => floor.index))));
  const range = computed(() => {
    const on = [...shown()];
    return on.length ? { low: Math.min(...on), high: Math.max(...on) } : { low: 0, high: 0 };
  });
  const name = (index: number) => {
    const floor = floors()[index];
    return !floor ? '' : floor.roof ? 'Roof' : `Floor ${index + 1} · ${Math.round(floor.top / 100)} m`;
  };
  const label = computed(() => {
    const [{ low, high }, all] = [range(), floors()];
    const count = all.filter((floor) => !floor.roof).length;
    if (shown().size === all.length) return `All ${count} floors`;
    if (low === high) return name(low);
    const roof = all[high]?.roof;
    const to = roof ? count : high + 1;
    const floorsText = low + 1 === to ? `Floor ${to}` : `Floors ${low + 1} to ${to}`;
    const gaps = high - low + 1 - shown().size;
    return `${floorsText} of ${count}${roof ? ' and the roof' : ''}${gaps ? `, ${gaps} hidden between` : ''}`;
  });
  effect(() => {
    const [all, on] = [floors(), shown()];
    if (!hasFloors() || on.size === all.length) return untracked(() => view.show(null));
    const { low, high } = range();
    const at = (metres: number) => {
      let index = 0;
      for (const floor of all) if (!floor.roof && floor.top <= metres * 100 + 5) index = floor.index;
      return index;
    };
    untracked(() =>
      view.show({
        low: low === 0 ? -Infinity : all[low].underside / 100,
        high: high + 1 < all.length ? all[high + 1].underside / 100 : Infinity,
        shows: (metres) => on.has(at(metres)),
      }),
    );
  });

  const group = Object.assign(new THREE.Group(), { name: 'foundations' });
  const materials: THREE.Material[] = [];
  const colourOf = (factoryId: string | null) =>
    outlineColours[(view.factories() ?? []).findIndex((f) => f.factoryId === factoryId) % outlineColours.length] ??
    '#8a939c';

  effect(() => {
    const [all, area, looks_, detail] = [slabs(), view.area(), look(), found()];
    const factoryId = view.factory();
    const started = performance.now();
    emptyGroup(group);
    materials.splice(0).forEach((material) => material.dispose());
    if (!all || (factoryId !== undefined && !detail)) return;
    const middle = middleOf(area);
    const bySlab = new Map<number, Piece[]>();
    const inside = all.inside(area);
    for (const piece of inside) {
      // Pieces on no slab go together per metre of height, so each hides with the floor it's at.
      const together = piece[8] === -1 ? -1e6 - Math.round((piece[2] - piece[6]) / 100) : piece[8];
      const known = bySlab.get(together);
      if (known) known.push(piece);
      else bySlab.set(together, [piece]);
    }
    for (const [together, pieces] of bySlab) {
      const slab = Math.max(-1, together);
      const owner = slab === -1 ? null : all.ownerOf(slab);
      const kind =
        factoryId === undefined
          ? owner ? 'own' : 'ground'
          : owner === factoryId
            ? 'own'
            : slab !== -1 && all.machinesOn(slab).has(factoryId)
              ? 'ground'
              : 'other';
      const edge = kind === 'own' ? colourOf(owner) : kind === 'ground' ? '#c9b48f' : '#7d858c';
      const fill = kind === 'own' ? '#aab3bd' : kind === 'ground' ? '#8d7f6a' : '#7d858c';
      const { faces, lines, grid } = geometryOf(pieces, middle);
      const top = slab === -1 ? Math.min(...pieces.map((p) => p[2] - p[6])) : all.top(slab);
      const faded = kind === 'other';
      const body = (opacity: number) => {
        const material = new THREE.MeshLambertMaterial({
          color: fill, side: THREE.DoubleSide, clippingPlanes: view.areaClips,
          polygonOffset: true, polygonOffsetFactor: 1, polygonOffsetUnits: 1,
          transparent: opacity < 1, opacity, depthWrite: opacity === 1,
        });
        materials.push(material);
        return material;
      };
      const seeThrough = { solid: 1, glass: 0.25, outline: 0.03, dollhouse: 0.03 }[looks_];
      const line = new THREE.LineBasicMaterial({
        color: edge, clippingPlanes: view.areaClips, transparent: true, opacity: faded ? 0.25 : 0.9,
      });
      materials.push(line);
      const mesh = new THREE.Mesh(faces, body(faded ? Math.min(0.12, seeThrough) : seeThrough));
      mesh.userData = {
        slab, top, kind, normal: mesh.material, solid: body(faded ? 0.12 : 1),
        stop: detail && slab !== -1 ? detail.stopOf(slab) : detail ? stopAt(detail.floors, top) : 0,
      };
      mesh.add(new THREE.LineSegments(lines, line));
      // The grid: where two foundations of the slab meet, fainter than the slab's outer edge.
      const gridLine = new THREE.LineBasicMaterial({
        color: '#1d2329', clippingPlanes: view.areaClips, transparent: true, opacity: faded ? 0.12 : 0.4, depthWrite: false,
      });
      materials.push(gridLine);
      const gridLines = new THREE.LineSegments(grid, gridLine);
      gridLines.raycast = () => undefined;
      mesh.add(gridLines);
      group.add(mesh);
    }
    untracked(() => {
      see();
      took.set(`${inside.length} pieces in ${bySlab.size} slabs, drawn in ${Math.round(performance.now() - started)} ms`);
    });
  });
  const see = () => {
    const [on, limit, floored, withOthers, dollhouse] = [
      shown(), view.cutOff(), hasFloors(), others(), look() === 'dollhouse',
    ];
    const lowest = range().low;
    for (const mesh of group.children) {
      const { stop, top, kind, normal, solid } = mesh.userData;
      mesh.visible =
        (withOthers || kind !== 'other') &&
        (floored ? on.has(stop) : limit === null || top / 100 <= limit);
      if (mesh instanceof THREE.Mesh) mesh.material = dollhouse && floored && stop === lowest ? solid : normal;
    }
  };
  effect(see);

  const layer: SceneLayer = {
    drawing: [{ group, dispose: () => (emptyGroup(group), materials.forEach((m) => m.dispose())) }],
    lit: signal(null),
    pieces: {
      names: signal([]),
      pressed: signal(null),
      pressable: () => group.children.filter((mesh) => mesh.visible),
      pickAt: (hit) => {
        // Seen through, a slab gives way to whatever is behind it.
        const material = hit.object instanceof THREE.Mesh ? hit.object.material : null;
        if (material && material.opacity < 1) hit.distance += 1e6;
        // A slab only stops the press from reaching what's behind it: the owner has no use for its details.
        return () => undefined;
      },
      letGo: () => undefined,
    },
  };

  return {
    layer, look, share, apart, others, took, floors, hasFloors, shown, range, label, name,
    ready: computed(() => slabs() !== null),
    missing: computed(() => data.hasValue() && data.value() === null),
    setRange: (low: number, high: number) =>
      shown.set(new Set(floors().map((f) => f.index).filter((i) => i >= Math.min(low, high) && i <= Math.max(low, high)))),
    showAll: () => shown.set(new Set(floors().map((f) => f.index))),
    // Outside what's shown, everything up to this floor joins; a floor hidden in between comes back alone.
    addOrHide: (index: number) => {
      const next = new Set(shown());
      const { low, high } = range();
      if (!next.delete(index)) {
        next.add(index);
        for (let i = high + 1; i < index; i++) next.add(i);
        for (let i = index + 1; i < low; i++) next.add(i);
      }
      if (next.size) shown.set(next);
    },
    toggle: (index: number) => {
      const next = new Set(shown());
      if (!next.delete(index)) next.add(index);
      if (next.size) shown.set(next);
    },
  };
}

export function stopAt(floors: Floor[], z: number): number {
  let at = 0;
  for (const floor of floors) if (!floor.roof && floor.top <= z + 5) at = floor.index;
  return at;
}

export type OutlinedFactories = OutlinedFactory[];

const sides = [{ at: [1, 0] }, { at: [-1, 0] }, { at: [0, 1] }, { at: [0, -1] }];

// How deep a piece hangs or how high it stands, 0 to 1, at a and b from -1 to 1 across it.
// A quarter pipe is full up to 4 m from its thick end (the radius of a pillar, which it merges into), then curves out to 8 m.
const curved = (t: number) => 1 - Math.sqrt(1 - (1 - Math.min(1, Math.max(0, t))) ** 2);
const even = (n: number) => Array.from({ length: n + 1 }, (_, i) => (2 * i) / n - 1);
const curveCuts = [-1, ...Array.from({ length: 9 }, (_, i) => 1 - Math.cos((i / 8) * (Math.PI / 2)))];
interface Shape {
  cuts: [number[], number[]];
  top(a: number, b: number): number;
  bottom(a: number, b: number): number;
}
const flat: [number[], number[]] = [even(1), even(1)];
const shapes: Record<number, Shape> = {
  0: { cuts: flat, top: () => 1, bottom: () => -1 },
  2: { cuts: flat, top: (a) => -a, bottom: () => -1 }, // ramp
  3: { cuts: flat, top: () => 1, bottom: (a) => -a }, // inverted ramp
  4: { cuts: [even(6), even(6)], top: () => 1, bottom: (a, b) => -Math.max(a, -b) }, // inverted corners
  5: { cuts: [even(6), even(6)], top: () => 1, bottom: (a, b) => -Math.max(-a, -b) },
  6: { cuts: [even(1), curveCuts], top: () => 1, bottom: (_, b) => 1 - 2 * curved(b) }, // inverted quarter pipe
  7: { cuts: [curveCuts, curveCuts], top: () => 1, bottom: (a, b) => 1 - 2 * curved(Math.hypot(a + 1, b + 1) - 1) },
  8: { cuts: [curveCuts, curveCuts], top: (a, b) => 2 * curved(Math.hypot(a + 1, b + 1) - 1) - 1, bottom: () => -1 },
};
const roundSteps = 8;

// One geometry per slab: no faces where two of its foundations meet, only the lines of the grid.
function geometryOf(pieces: Piece[], middle: { x: number; y: number }) {
  const grid = new Map<string, Piece[]>();
  for (const p of pieces) grid.set(key(p[0], p[1]), [...(grid.get(key(p[0], p[1])) ?? []), p]);
  const beside = (x: number, y: number, me: Piece) => {
    for (const a of [-1, 0, 1])
      for (const b of [-1, 0, 1])
        for (const p of grid.get(key(x + a * cell, y + b * cell)) ?? [])
          if (p !== me && (p[7] === 0 || p[9] >= 6) && p[6] >= me[6] && within(rectOf(p), x, y)) return true;
    return false;
  };
  const [faces, lines, seams]: number[][] = [[], [], []];
  for (const p of pieces) {
    const turn = p[7] === 2 ? new THREE.Quaternion(p[10], p[11], p[12], p[13]) : new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(0, 0, 1), p[3]);
    const at = (a: number, b: number, up: number): [number, number, number] => {
      const v = new THREE.Vector3(a * p[4], b * p[5], up * p[6]).applyQuaternion(turn);
      return toScene({ x: p[0] + v.x, y: p[1] + v.y, z: p[2] + v.z }, middle);
    };
    const quad = (...c: [number, number, number][]) => faces.push(...c[0], ...c[1], ...c[2], ...c[0], ...c[2], ...c[3]);
    const round = p[9] === 1;
    const shape = shapes[p[9]] ?? shapes[0];
    // A wall from one point to the next, with its top and bottom edges as lines.
    const wall = (a: number, b: number, c: number, d: number) => {
      const [t0, t1] = [at(a, b, shape.top(a, b)), at(c, d, shape.top(c, d))];
      const [b0, b1] = [at(a, b, shape.bottom(a, b)), at(c, d, shape.bottom(c, d))];
      quad(t0, t1, b1, b0);
      lines.push(...t0, ...t1, ...b1, ...b0);
    };
    if (round) {
      // A quarter circle around its corner at -1, -1: four of them make a round pillar.
      const rim = (i: number): [number, number] => {
        const angle = (i / roundSteps) * (Math.PI / 2);
        return [2 * Math.cos(angle) - 1, 2 * Math.sin(angle) - 1];
      };
      for (let i = 0; i < roundSteps; i++) {
        const [a, b] = [rim(i), rim(i + 1)];
        for (const up of [1, -1]) faces.push(...at(-1, -1, up), ...at(a[0], a[1], up), ...at(b[0], b[1], up));
        wall(a[0], a[1], b[0], b[1]);
      }
    } else {
      const quarter = p[9] >= 7;
      // Around a corner the mesh goes round as well: the first cut is how far out, the second the angle.
      const spot = (i: number, j: number): [number, number] => {
        if (!quarter) return [shape.cuts[0][i], shape.cuts[1][j]];
        const [far, angle] = [shape.cuts[0][i] + 1, (j / roundSteps) * (Math.PI / 2)];
        return [far * Math.cos(angle) - 1, far * Math.sin(angle) - 1];
      };
      const across = quarter ? roundSteps : shape.cuts[1].length - 1;
      for (let i = 0; i < shape.cuts[0].length - 1; i++)
        for (let j = 0; j < across; j++)
          for (const side of [shape.top, shape.bottom]) {
            const c = (k: number, l: number) => { const [a, b] = spot(k, l); return at(a, b, side(a, b)); };
            quad(c(i, j), c(i + 1, j), c(i + 1, j + 1), c(i, j + 1));
          }
      if (quarter)
        for (let j = 0; j < across; j++) wall(...spot(shape.cuts[0].length - 1, j), ...spot(shape.cuts[0].length - 1, j + 1));
    }
    for (const side of sides) {
      if ((round || p[9] >= 7) && side.at[0] + side.at[1] > 0) continue;
      const c = [Math.cos(p[3]), Math.sin(p[3])];
      const [ox, oy] = [side.at[0] * (p[4] + 10), side.at[1] * (p[5] + 10)];
      const meets = (p[7] === 0 || p[9] >= 6) && beside(p[0] + ox * c[0] - oy * c[1], p[1] + ox * c[1] + oy * c[0], p);
      const axis = side.at[0] === 0 ? 0 : 1;
      const cuts = shape.cuts[axis];
      for (let i = 0; i < cuts.length - 1; i++) {
        const [k, l] = [cuts[i], cuts[i + 1]];
        if (meets) {
          const ends = axis === 0 ? [[k, side.at[1]], [l, side.at[1]]] : [[side.at[0], k], [side.at[0], l]];
          for (const height of [shape.top, shape.bottom]) for (const [a, b] of ends) seams.push(...at(a, b, height(a, b)));
        } else if (axis === 0) wall(k, side.at[1], l, side.at[1]);
        else wall(side.at[0], k, side.at[0], l);
      }
    }
  }
  const made = (positions: number[]) =>
    new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  const solid = made(faces);
  solid.computeVertexNormals();
  return { faces: solid, lines: made(lines), grid: made(seams) };
}
