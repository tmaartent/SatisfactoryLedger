// PROTOTYPE for #356, throwaway: lives only on branch prototype/356-rails-in-3d.
// Three ways to show the rails in the 3D view of an area, switched with ?variant=A|B|C:
//   A  two tabs (Rail design, Trains), tracks as flat ribbons, the chosen risk lit up
//   B  one Rails tab by place, tracks as rails and sleepers, everything else fades while a risk is chosen
//   C  no list: a pin over every risk in the view, click one to see it and its trains
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailsResponse } from '../../api/models/rails-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrackResponse } from '../../api/models/track-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrackSpanResponse } from '../../api/models/track-span-response';
import { Position } from '../../shared/display';
import { blockColour, markerColours, trainColour } from '../rails/rail-layer';
import { Area, inArea, toScene } from './area-model';

export type RailVariant = 'A' | 'B' | 'C';
export const railVariants: { key: RailVariant; name: string }[] = [
  { key: 'A', name: 'Two tabs, ribbons' },
  { key: 'B', name: 'One Rails tab, focus' },
  { key: 'C', name: 'Pins in the scene' },
];

export interface RailPick {
  key: string;
  source: 'design' | 'train';
  risk: RailDesignRiskResponse | TrainRiskResponse;
  title: string;
  summary: string;
  order: string;
  orderTitle: string;
  trains: string[];
  at: Position;
  place: string;
}

const NeutralRail = '#9e9e9e';
const UnusedRail = '#555b60';
const PickedColour = '#ffeb3b';
const TailColour = '#e53935';
const StandsColour = '#ffffff';
export const orderColours: Record<string, string> = {
  stopsTrains: '#e53935',
  trainErrors: '#e53935',
  canLockOrCollide: '#fb8c00',
  canLock: '#fb8c00',
  worksBadly: '#fdd835',
  minor: '#90a4ae',
};
const orderTitles: Record<string, string> = {
  stopsTrains: 'Stops trains',
  trainErrors: 'Train errors',
  canLockOrCollide: 'Can lock or collide',
  canLock: 'Can lock',
  worksBadly: 'Works badly',
  minor: 'Minor',
};

const centimetres = (p: TrackPosition): Position => ({ x: p.x * 100, y: p.y * 100, z: p.z * 100 });

export function trackInArea(track: TrackResponse, area: Area): boolean {
  return track.curve.some((point) => inArea(centimetres(point.location), area));
}

export function unusedNetworks(rails: RailsResponse): Set<number> {
  const network = new Map(rails.tracks.map((track) => [track.id, track.railNetwork]));
  const used = new Set<number>();
  for (const train of rails.trains)
    for (const leg of train.legs)
      for (const track of leg.tracks) {
        const n = network.get(track);
        if (n !== undefined) used.add(n);
      }
  return new Set(rails.tracks.map((track) => track.railNetwork).filter((n) => !used.has(n)));
}

export function railPicks(
  rails: RailsResponse,
  design: RailDesignRisksResponse | undefined,
  area: Area,
  showUnused: boolean,
): RailPick[] {
  const stationNames = new Map(rails.stations.map((station) => [station.id, station.name]));
  const signalIds = new Set(rails.signals.map((signal) => signal.id));
  const siteNames: Record<string, string> = {
    trackEnd: 'Track end',
    signal: 'Signal',
    block: 'Block',
    stretch: 'Stretch',
    station: 'Station',
    train: 'Train',
    blocks: 'Blocks',
  };
  const nearest = (p: TrackPosition) =>
    rails.stations
      .map((station) => ({ name: station.name, d: Math.hypot(station.from.x - p.x, station.from.y - p.y) }))
      .sort((a, b) => a.d - b.d)[0];
  const placeOf = (sitsAt: string, site: string, p: TrackPosition) => {
    const named = stationNames.get(sitsAt);
    if (named) return `Station ${named}`;
    const near = nearest(p);
    const what = signalIds.has(sitsAt) ? 'Signal' : (siteNames[site] ?? site);
    return near ? `${what} near ${near.name} (${Math.round(near.d)} m)` : what;
  };
  const picks: RailPick[] = [];
  for (const risk of design?.risks ?? []) {
    if (!risk.position || (risk.unused && !showUnused)) continue;
    const at = centimetres(risk.position);
    if (!inArea(at, area)) continue;
    const kind = design!.kinds.find((k) => k.kind === risk.kind)!;
    picks.push({
      key: `d:${risk.kind}:${risk.sitsAt}`,
      source: 'design',
      risk,
      title: kind.title,
      summary: kind.summary,
      order: kind.order,
      orderTitle: orderTitles[kind.order],
      trains: risk.trains,
      at,
      place: placeOf(risk.sitsAt, risk.site, risk.position),
    });
  }
  const seen = new Set<string>();
  for (const train of rails.trains)
    for (const risk of train.risks) {
      if (!risk.position) continue;
      const at = centimetres(risk.position);
      if (!inArea(at, area)) continue;
      const key = `t:${risk.kind}:${risk.sitsAt}:${[...risk.trains].sort().join(',')}`;
      if (seen.has(key)) continue;
      seen.add(key);
      const kind = rails.trainRiskKinds.find((k) => k.kind === risk.kind)!;
      picks.push({
        key,
        source: 'train',
        risk,
        title: kind.title,
        summary: kind.summary,
        order: kind.order,
        orderTitle: orderTitles[kind.order],
        trains: [...new Set([...risk.trains, ...risk.heldUp])],
        at,
        place: placeOf(risk.sitsAt, risk.site, risk.position),
      });
    }
  return picks;
}

export interface RailDrawing {
  rails: RailsResponse;
  design: RailDesignRisksResponse | undefined;
  area: Area;
  variant: RailVariant;
  blocks: boolean;
  picks: RailPick[];
  pick: RailPick | null;
  routes: string[];
}

export class RailScene {
  readonly group = new THREE.Group();
  readonly pins: THREE.Object3D[] = [];
  private readonly materials = new Map<string, THREE.MeshLambertMaterial>();

  draw(d: RailDrawing): void {
    this.group.traverse((o) => {
      if (o instanceof THREE.Mesh) o.geometry.dispose();
    });
    this.group.clear();
    this.pins.length = 0;
    const middle = { x: (d.area.x0 + d.area.x1) / 2, y: (d.area.y0 + d.area.y1) / 2 };
    const at = (p: TrackPosition) => new THREE.Vector3(...toScene(centimetres(p), middle));
    const unused = unusedNetworks(d.rails);
    const focus = d.variant === 'B' && d.pick !== null;
    const inErrors = new Set((d.design?.risks ?? []).flatMap((risk) => risk.signalsInError));
    const tracks = d.rails.tracks.filter((track) => trackInArea(track, d.area));
    const byId = new Map(d.rails.tracks.map((track) => [track.id, track]));

    const groups = new Map<string, THREE.BufferGeometry[]>();
    const add = (colour: string, geometry: THREE.BufferGeometry) =>
      groups.set(colour, [...(groups.get(colour) ?? []), geometry]);
    for (const track of tracks) {
      const points = sample(track).map(at);
      const colour = unused.has(track.railNetwork)
        ? UnusedRail
        : d.blocks
          ? blockColour(track.blockColour)
          : NeutralRail;
      if (d.variant === 'A') {
        add(colour, ribbon(points, 3, 0.05));
        if (d.blocks && track.pathBlock) add('#ffffff', ribbon(points, 0.5, 0.1));
      } else if (d.variant === 'B') {
        add('#b0bec5', tube(offset(points, 0.75), 0.12));
        add('#b0bec5', tube(offset(points, -0.75), 0.12));
        add(colour, sleepers(points, d.blocks && track.pathBlock ? 0.8 : 1.6));
      } else add(colour, tube(points, 0.45));
    }
    for (const [colour, geometries] of groups)
      this.mesh(mergeGeometries(geometries), colour, focus ? 0.15 : 1);

    for (const signal of d.rails.signals) {
      if (!inArea(centimetres(signal.at), d.area)) continue;
      const colour = inErrors.has(signal.id)
        ? '#e53935'
        : signal.kind === 'path'
          ? '#ffb300'
          : '#eceff1';
      const base = at(signal.at);
      const towards = new THREE.Vector3(signal.towards.x, signal.towards.z, signal.towards.y);
      const side = new THREE.Vector3(-towards.z, 0, towards.x).multiplyScalar(2.5);
      if (d.variant !== 'C') {
        const post = new THREE.CylinderGeometry(0.15, 0.15, 4).translate(0, 2, 0);
        this.mesh(post.translate(base.x + side.x, base.y, base.z + side.z), '#78909c', focus ? 0.15 : 1);
      }
      const cone = new THREE.ConeGeometry(0.7, 1.6, 12);
      cone.applyQuaternion(
        new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), towards.clone().normalize()),
      );
      cone.translate(base.x + side.x, base.y + (d.variant === 'C' ? 1.5 : 4.5), base.z + side.z);
      this.mesh(cone, colour, focus ? 0.15 : 1);
    }
    for (const stop of d.rails.bufferStops) {
      if (!inArea(centimetres(stop.at), d.area)) continue;
      const p = at(stop.at);
      this.mesh(new THREE.BoxGeometry(3.5, 1.5, 1.5).translate(p.x, p.y + 0.75, p.z), markerColours.bufferStop, focus ? 0.15 : 1);
    }
    for (const station of d.rails.stations) {
      if (!inArea(centimetres(station.from), d.area) && !inArea(centimetres(station.to), d.area)) continue;
      this.slab(at(station.from), at(station.to), 3, markerColours.station, focus ? 0.15 : 0.9);
      for (const platform of station.platforms)
        this.slab(at(platform.from), at(platform.to), 2, markerColours[platform.kind], focus ? 0.15 : 0.9);
    }

    const across = Math.max(d.area.x1 - d.area.x0, d.area.y1 - d.area.y0) / 100;
    const pin = Math.max(12, across / 40);
    if (d.variant === 'C')
      for (const pick of d.picks) {
        const top = at({ x: pick.at.x / 100, y: pick.at.y / 100, z: pick.at.z / 100 });
        const chosen = d.pick?.key === pick.key;
        this.mesh(new THREE.CylinderGeometry(pin / 120, pin / 120, pin).translate(top.x, top.y + pin / 2, top.z), '#eceff1', 1);
        const head = this.mesh(
          new THREE.SphereGeometry((chosen ? 0.18 : 0.11) * pin, 16, 12).translate(top.x, top.y + pin * 1.05, top.z),
          chosen ? PickedColour : orderColours[pick.order],
          1,
        );
        head.userData = { pick };
        this.pins.push(head);
      }

    const trainIndex = new Map(d.rails.trains.map((train, i) => [train.id, i]));
    for (const id of d.routes) {
      const train = d.rails.trains.find((t) => t.id === id);
      if (!train) continue;
      const route = train.legs
        .flatMap((leg) => leg.tracks)
        .map((t) => byId.get(t))
        .filter((t): t is TrackResponse => !!t && trackInArea(t, d.area));
      const geometries = route.map((t) => tube(sample(t).map(at).map((v) => v.clone().setY(v.y + 1.2)), 0.35));
      if (geometries.length) this.mesh(mergeGeometries(geometries), trainColour(trainIndex.get(id)!), 0.85);
    }

    if (d.pick) {
      const lit = d.pick.risk.tracks
        .map((t) => byId.get(t))
        .filter((t): t is TrackResponse => !!t && trackInArea(t, d.area))
        .map((t) => tube(sample(t).map(at).map((v) => v.clone().setY(v.y + 0.4)), 0.8));
      if (lit.length) this.mesh(mergeGeometries(lit), PickedColour, 0.75);
      const standing = 'standing' in d.pick.risk ? d.pick.risk.standing : null;
      if (standing) {
        this.spans(standing.stands, byId, at, StandsColour);
        this.spans(standing.tail, byId, at, TailColour);
      }
      const p = at({ x: d.pick.at.x / 100, y: d.pick.at.y / 100, z: d.pick.at.z / 100 });
      this.mesh(new THREE.TorusGeometry(6, 0.4, 8, 32).rotateX(Math.PI / 2).translate(p.x, p.y + 0.5, p.z), PickedColour, 1);
    }
  }

  bounds(): THREE.Box3 | null {
    const box = new THREE.Box3().setFromObject(this.group);
    return box.isEmpty() ? null : box;
  }

  boundsOfPick(pick: RailPick, area: Area): THREE.Box3 {
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const p = new THREE.Vector3(...toScene(pick.at, middle));
    return new THREE.Box3().setFromCenterAndSize(p, new THREE.Vector3(60, 20, 60));
  }

  dispose(): void {
    this.group.traverse((o) => {
      if (o instanceof THREE.Mesh) o.geometry.dispose();
    });
    this.materials.forEach((m) => m.dispose());
  }

  private spans(
    spans: TrackSpanResponse[],
    byId: Map<string, TrackResponse>,
    at: (p: TrackPosition) => THREE.Vector3,
    colour: string,
  ): void {
    const geometries = spans.flatMap((span) => {
      const track = byId.get(span.track);
      if (!track) return [];
      const points = partOf(sample(track), track.lengthMetres, span.from, span.to).map(at);
      return points.length >= 2 ? [tube(points.map((v) => v.clone().setY(v.y + 2)), 0.9)] : [];
    });
    if (geometries.length) this.mesh(mergeGeometries(geometries), colour, 1);
  }

  private slab(from: THREE.Vector3, to: THREE.Vector3, height: number, colour: string, opacity: number): void {
    const along = new THREE.Vector3().subVectors(to, from);
    const box = new THREE.BoxGeometry(Math.max(along.length(), 1), height, 7);
    box.rotateY(-Math.atan2(along.z, along.x));
    const middle = from.clone().add(to).multiplyScalar(0.5);
    this.mesh(box.translate(middle.x, middle.y + height / 2 + 0.3, middle.z), colour, opacity);
  }

  private mesh(geometry: THREE.BufferGeometry, colour: string, opacity: number): THREE.Mesh {
    const key = `${colour}:${opacity}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        transparent: opacity < 1,
        opacity,
        depthWrite: opacity >= 1,
        side: THREE.DoubleSide,
      });
      this.materials.set(key, material);
    }
    const mesh = new THREE.Mesh(geometry, material);
    this.group.add(mesh);
    return mesh;
  }
}

function sample(track: TrackResponse): TrackPosition[] {
  const out: TrackPosition[] = [];
  for (let i = 0; i + 1 < track.curve.length; i++) {
    const [a, b] = [track.curve[i], track.curve[i + 1]];
    for (let s = 0; s < 8; s++) {
      const t = s / 8;
      const h = [2 * t ** 3 - 3 * t ** 2 + 1, t ** 3 - 2 * t ** 2 + t, -2 * t ** 3 + 3 * t ** 2, t ** 3 - t ** 2];
      const axis = (k: 'x' | 'y' | 'z') =>
        h[0] * a.location[k] + h[1] * a.leaveTangent[k] + h[2] * b.location[k] + h[3] * b.arriveTangent[k];
      out.push({ x: axis('x'), y: axis('y'), z: axis('z') });
    }
  }
  out.push(track.curve[track.curve.length - 1].location);
  return out;
}

function partOf(points: TrackPosition[], lengthMetres: number, from: number, to: number): TrackPosition[] {
  if (from > to) return partOf(points, lengthMetres, to, from).reverse();
  const along = [0];
  for (let i = 1; i < points.length; i++)
    along.push(along[i - 1] + Math.hypot(points[i].x - points[i - 1].x, points[i].y - points[i - 1].y, points[i].z - points[i - 1].z));
  const scale = along[along.length - 1] / (lengthMetres || 1);
  return points.filter((_, i) => along[i] >= from * scale - 0.5 && along[i] <= to * scale + 0.5);
}

function offset(points: THREE.Vector3[], by: number): THREE.Vector3[] {
  return points.map((p, i) => {
    const next = points[Math.min(i + 1, points.length - 1)];
    const prev = points[Math.max(i - 1, 0)];
    const dir = new THREE.Vector3().subVectors(next, prev).setY(0).normalize();
    return p.clone().add(new THREE.Vector3(-dir.z, 0, dir.x).multiplyScalar(by));
  });
}

function ribbon(points: THREE.Vector3[], width: number, lift: number): THREE.BufferGeometry {
  const left = offset(points, width / 2);
  const right = offset(points, -width / 2);
  const positions: number[] = [];
  for (let i = 0; i + 1 < points.length; i++) {
    const [a, b, c, e] = [left[i], right[i], left[i + 1], right[i + 1]];
    for (const v of [a, c, b, b, c, e]) positions.push(v.x, v.y + lift, v.z);
  }
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.computeVertexNormals();
  return geometry;
}

function tube(points: THREE.Vector3[], radius: number): THREE.BufferGeometry {
  return new THREE.TubeGeometry(new THREE.CatmullRomCurve3(points), Math.max(2, points.length), radius, 6, false);
}

function sleepers(points: THREE.Vector3[], every: number): THREE.BufferGeometry {
  const pieces: THREE.BufferGeometry[] = [];
  let carried = 0;
  for (let i = 0; i + 1 < points.length; i++) {
    const [a, b] = [points[i], points[i + 1]];
    const length = a.distanceTo(b);
    const dir = new THREE.Vector3().subVectors(b, a).normalize();
    for (let s = carried; s < length; s += every) {
      const p = a.clone().addScaledVector(dir, s);
      pieces.push(new THREE.BoxGeometry(0.35, 0.2, 2.6).rotateY(-Math.atan2(dir.z, dir.x)).translate(p.x, p.y + 0.1, p.z));
      carried = s + every - length;
    }
    if (carried < 0) carried = 0;
  }
  return pieces.length ? mergeGeometries(pieces) : new THREE.BufferGeometry();
}
