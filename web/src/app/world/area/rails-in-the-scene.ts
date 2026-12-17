import {
  computed,
  effect,
  inject,
  resource,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { Api } from '../../api/api';
import { getRailDesignRisks } from '../../api/fn/world/get-rail-design-risks';
import { getRails } from '../../api/fn/world/get-rails';
import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { SignalResponse } from '../../api/models/signal-response';
import { TrackPosition } from '../../api/models/track-position';
import { loaded } from '../../shared/loaded';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { Blocks, TrackLooks, trackKeyColours, trackLooks } from '../rails/track-looks';
import { markerColours, signalColours } from '../rails/rail-layer';
import {
  railDesignChoice,
  RailDesignDetails,
  railDesignDetails,
  railDesignListing,
} from '../rails/rail-design-listing';
import { disposeGeometry, Press, Stage } from '../stage/stage';
import {
  Area,
  inArea,
  inCentimetres,
  sampleCurve3d,
  toScene,
  UnconnectedToFactoryOpacity,
} from './area-model';
import { pieceAt, pieceStarts } from './merged-pieces';
import { curveInCentimetres, railsInArea } from './rails-in-area';

export interface RailKey {
  tracks: { colour: string; text: string };
  unused: string;
  signalInError: string;
}

export interface RailPiece {
  title: string;
  status: string | null;
  lines: string[];
}

export interface RailHit {
  metresFromCamera: number;
  pick(): void;
}

export interface RailsInTheScene {
  readonly key: Signal<RailKey | null>;
  readonly designReport: Signal<RailDesignRisksResponse | undefined>;
  readonly designRisksFailed: Signal<string | null>;
  readonly showUnusedDesignRisks: WritableSignal<boolean>;
  readonly pickedDesignRisk: WritableSignal<RailDesignRiskResponse | null>;
  readonly chosenDesignRisk: Signal<RailDesignDetails | null>;
  readonly picked: Signal<RailPiece | null>;
  hitBy(press: Pick<Press, 'hits'>): RailHit | null;
  letGo(): void;
  bounds(): THREE.Box3;
  attach(stage: Pick<Stage, 'scene'>): void;
  dispose(): void;
}

export interface RailsView {
  snapshot: () => { id: string } | undefined;
  shapes: () => MapRails | undefined;
  area: () => Area;
  factoryView: () => boolean;
  openTab: () => string | undefined;
  frame: (box: THREE.Box3) => void;
  clips: THREE.Plane[];
}

const RailDesignTab = 'rail-design';

const TrackWidth = 3;
const TrackLift = 0.05;
const PathBlockMarkWidth = 0.5;
const PathBlockMarkLift = 0.1;
const PathBlockMarkColour = '#ffffff';
const SignalPostHeight = 4;
const SignalBesideTrack = 2.5;
const SignalPostColour = '#78909c';
const BufferStopSize = { along: 1.5, high: 1.5, across: 3.5 };
const StationHeight = 3;
const PlatformHeight = 2;
const SlabDepth = 7;
const SlabLift = 0.3;
const PickedRiskColour = '#ffeb3b';
const PickedRiskRenderOrder = 10;
const PickedTrackWidth = 4.5;
const PickedTrackLift = 0.3;
const PickedSignalRadius = 1.2;
const PickedRingRadius = 6;
const PickedRingLift = 0.5;

const noRails: MapRails = { tracks: [], signals: [], bufferStops: [], stations: [] };

export function railsInTheScene(view: RailsView): RailsInTheScene {
  const api = inject(Api);
  const answer = resource({
    params: view.snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRails, params), abortSignal),
  });
  const blocks = computed((): Blocks => {
    const error = answer.error();
    if (error) return { state: 'failed', reason: problemMessage(error) };
    const rails = loaded(answer);
    return rails ? { state: 'ready', tracks: rails.tracks } : { state: 'pending' };
  });
  const inView = computed(() => railsInArea(view.shapes() ?? noRails, view.area()));
  const looks = computed(() => trackLooks(inView().tracks, blocks()));
  const designRisks = resource({
    params: view.snapshot,
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => api.invoke$Response(getRailDesignRisks, params), abortSignal),
  });
  const designReport = computed(() => {
    const report = loaded(designRisks);
    const area = view.area();
    return (
      report && {
        ...report,
        risks: report.risks.filter(
          (risk) => risk.position !== null && inArea(inCentimetres(risk.position), area),
        ),
      }
    );
  });
  const designChoice = railDesignChoice(designReport);
  const signalsInError = computed(() => {
    const report = loaded(designRisks);
    const showUnused = designChoice.showUnused();
    return new Set(
      report
        ? railDesignListing(report, showUnused).listed.flatMap((risk) => risk.signalsInError)
        : [],
    );
  });
  const drawing = new RailDrawing(view.clips);
  const pickedPiece = signal<PieceRef | null>(null);

  const place = () => {
    drawing.place(inView(), middleOf(view.area()), view.factoryView());
    untracked(() => drawing.colour(looks(), signalsInError()));
  };
  effect(place);
  effect(() => drawing.colour(looks(), signalsInError()));
  let framed: RailDesignRiskResponse | null = null;
  effect(() => {
    const risk = view.openTab() === RailDesignTab ? designChoice.picked() : null;
    const bounds = drawing.highlight(view.shapes() ?? noRails, risk, middleOf(view.area()));
    if (risk && bounds && risk !== framed) untracked(() => view.frame(bounds));
    framed = bounds ? risk : null;
  });

  return {
    designReport,
    designRisksFailed: computed(() => {
      const error = designRisks.error();
      return error ? problemMessage(error) : null;
    }),
    showUnusedDesignRisks: designChoice.showUnused,
    pickedDesignRisk: designChoice.picked,
    chosenDesignRisk: computed(() => {
      const report = designReport();
      const risk = designChoice.picked();
      return report && risk ? railDesignDetails(report, risk) : null;
    }),
    key: computed(() => {
      if (inView().tracks.length === 0) return null;
      const legend = looks().legend;
      return {
        tracks: legend
          ? { colour: trackKeyColours.neutral, text: legend }
          : { colour: trackKeyColours.block, text: 'Tracks by block' },
        unused: trackKeyColours.unused,
        signalInError: signalColours.inError,
      };
    }),
    picked: computed(() => {
      const piece = pickedPiece();
      const networks = Math.max(0, ...(view.shapes()?.tracks ?? []).map((t) => t.railNetwork + 1));
      return piece && described(piece, inView(), networks, looks(), signalsInError());
    }),
    hitBy: (press) => {
      drawing.group.updateMatrixWorld(true);
      const hit = press
        .hits(drawing.pressable())
        .find((hit) => view.clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
      const piece = hit && pieceHit(hit);
      return piece ? { metresFromCamera: hit.distance, pick: () => pickedPiece.set(piece) } : null;
    },
    letGo: () => pickedPiece.set(null),
    bounds: () => {
      const middle = middleOf(view.area());
      return new THREE.Box3().setFromPoints(
        inView().tracks.flatMap((track) => pointsOf(track, middle)),
      );
    },
    attach: (stage) => {
      stage.scene.add(drawing.group);
      untracked(place);
    },
    dispose: () => drawing.dispose(),
  };
}

interface PieceRef {
  kind: 'track' | 'signal' | 'bufferStop' | 'station';
  id: string;
}

function pieceHit(hit: THREE.Intersection): PieceRef | null {
  const tracks: string[] | undefined = hit.object.userData['tracks'];
  if (tracks && hit.faceIndex != null)
    return { kind: 'track', id: tracks[pieceAt(hit.object.userData['starts'], hit.faceIndex)] };
  for (let object: THREE.Object3D | null = hit.object; object; object = object.parent)
    for (const kind of ['signal', 'bufferStop', 'station'] as const) {
      const piece: { id: string } | undefined = object.userData[kind];
      if (piece) return { kind, id: piece.id };
    }
  return null;
}

const signalNames = { block: 'Block signal', path: 'Path signal' };

function described(
  piece: PieceRef,
  rails: MapRails,
  networks: number,
  looks: TrackLooks,
  signalsInError: ReadonlySet<string>,
): RailPiece | null {
  switch (piece.kind) {
    case 'track': {
      const track = rails.tracks.find((track) => track.id === piece.id);
      if (!track) return null;
      const look = looks.of(track.id);
      return {
        title: 'Track',
        status: null,
        lines: [
          `${Math.round(track.lengthMetres)} m long`,
          look.block === null
            ? (looks.legend ?? 'In no block')
            : `${look.pathBlock ? 'Path block' : 'Block'} ${look.block + 1}`,
          `Rail network ${track.railNetwork + 1} of ${networks}` +
            (track.unused ? ', unused: no train stops on it' : ''),
        ],
      };
    }
    case 'signal': {
      const found = rails.signals.find((signal) => signal.id === piece.id);
      if (!found) return null;
      const inError = signalsInError.has(found.id);
      return {
        title: signalNames[found.kind],
        status: inError ? 'In error' : null,
        lines: [
          ...(found.twoWay ? ['One of a two-way pair'] : []),
          ...(inError ? [] : ['Not in error']),
        ],
      };
    }
    case 'bufferStop':
      return rails.bufferStops.some((stop) => stop.id === piece.id)
        ? { title: 'Buffer stop', status: null, lines: ['Closes this track end'] }
        : null;
    case 'station': {
      const station = rails.stations.find((station) => station.id === piece.id);
      if (!station) return null;
      const kinds = station.platforms.map((platform) => platform.kind).join(', ');
      return {
        title: 'Train station',
        status: null,
        lines: [station.name, kinds ? `Platforms in their row: ${kinds}` : 'No platforms'],
      };
    }
  }
}

function middleOf(area: Area): { x: number; y: number } {
  return { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
}

class RailDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'rails' });
  private readonly tracks = Object.assign(new THREE.Group(), { name: 'tracks' });
  private readonly pieces = Object.assign(new THREE.Group(), { name: 'rail-pieces' });
  private readonly lit = Object.assign(new THREE.Group(), { name: 'picked-rail-risk' });
  private readonly litMaterial = new THREE.MeshBasicMaterial({
    color: PickedRiskColour,
    side: THREE.DoubleSide,
    depthTest: false,
  });
  private readonly materials = new Map<string, THREE.MeshLambertMaterial>();
  private ribbons = new Map<string, { track: THREE.BufferGeometry; mark: THREE.BufferGeometry }>();
  private markers: THREE.Mesh[] = [];
  private faded = false;

  constructor(private readonly clips: THREE.Plane[]) {
    this.group.add(this.tracks, this.pieces, this.lit);
  }

  highlight(
    rails: MapRails,
    risk: Pick<RailDesignRiskResponse, 'tracks' | 'signals' | 'position'> | null,
    middle: { x: number; y: number },
  ): THREE.Box3 | null {
    this.lit.traverse(disposeGeometry);
    this.lit.clear();
    if (!risk) return null;
    const at = (position: TrackPosition) =>
      new THREE.Vector3(...toScene(inCentimetres(position), middle));
    const lit = (name: string, geometry: THREE.BufferGeometry, userData = {}) => {
      const mesh = new THREE.Mesh(geometry, this.litMaterial);
      Object.assign(mesh, { name, userData, renderOrder: PickedRiskRenderOrder });
      this.lit.add(mesh);
      return mesh;
    };
    const picked = new Set(risk.tracks);
    const tracks = rails.tracks.filter((track) => picked.has(track.id));
    if (tracks.length > 0)
      lit(
        'picked-risk',
        mergeGeometries(
          tracks.map((track) => ribbon(pointsOf(track, middle), PickedTrackWidth, PickedTrackLift)),
        ),
        { tracks: tracks.map((track) => track.id) },
      );
    const signals = new Set(risk.signals);
    for (const signal of rails.signals.filter((signal) => signals.has(signal.id)))
      lit(
        'picked-signal',
        new THREE.SphereGeometry(PickedSignalRadius, 12, 8).translate(0, SignalPostHeight + 0.5, 0),
        { signal },
      ).position.copy(footOf(signal, at));
    if (risk.position)
      lit(
        'picked-risk-place',
        new THREE.TorusGeometry(PickedRingRadius, 0.4, 8, 32).rotateX(Math.PI / 2),
      ).position.copy(at(risk.position).add(new THREE.Vector3(0, PickedRingLift, 0)));
    if (this.lit.children.length === 0) return null;
    this.lit.updateMatrixWorld(true);
    return new THREE.Box3().setFromObject(this.lit);
  }

  place(rails: MapRails, middle: { x: number; y: number }, faded: boolean): void {
    this.clear();
    this.faded = faded;
    const at = (position: TrackPosition) =>
      new THREE.Vector3(...toScene(inCentimetres(position), middle));
    this.ribbons = new Map(
      rails.tracks.map((track) => {
        const points = pointsOf(track, middle);
        return [
          track.id,
          {
            track: ribbon(points, TrackWidth, TrackLift),
            mark: ribbon(points, PathBlockMarkWidth, PathBlockMarkLift),
          },
        ];
      }),
    );
    const signals = rails.signals.map((signal) => this.signal(signal, at));
    this.markers = signals.map((signal) => signal.marker);
    const pieces = [
      ...signals.map((signal) => signal.group),
      ...rails.bufferStops.map((stop) => this.bufferStop(stop, at)),
      ...rails.stations.flatMap((station) => [
        this.slab('station', { station }, station, StationHeight, markerColours.station, at),
        ...station.platforms
          .filter((platform) => platform.kind === 'empty')
          .map((platform) =>
            this.slab(
              'platform',
              { platform, station },
              platform,
              PlatformHeight,
              markerColours.empty,
              at,
            ),
          ),
      ]),
    ];
    if (pieces.length > 0) this.pieces.add(...pieces);
  }

  colour(looks: TrackLooks, signalsInError: ReadonlySet<string>): void {
    for (const marker of this.markers) {
      const signal: SignalResponse = marker.userData['signal'];
      marker.material = this.material(
        signalsInError.has(signal.id) ? signalColours.inError : signalColours[signal.kind],
      );
    }
    this.clearTracks();
    const byColour = new Map<string, string[]>();
    for (const id of this.ribbons.keys()) {
      const colour = looks.of(id).colour;
      byColour.set(colour, [...(byColour.get(colour) ?? []), id]);
    }
    for (const [colour, ids] of byColour)
      this.addTracks('tracks', ids, colour, (id) => this.ribbons.get(id)!.track);
    const pathBlocks = [...this.ribbons.keys()].filter((id) => looks.of(id).pathBlock);
    if (pathBlocks.length > 0)
      this.addTracks(
        'path-blocks',
        pathBlocks,
        PathBlockMarkColour,
        (id) => this.ribbons.get(id)!.mark,
      );
  }

  private addTracks(
    name: string,
    ids: string[],
    colour: string,
    geometryOf: (id: string) => THREE.BufferGeometry,
  ): void {
    const mesh = new THREE.Mesh(mergeGeometries(ids.map(geometryOf)), this.material(colour));
    mesh.name = name;
    mesh.userData = {
      tracks: ids,
      starts: pieceStarts(ids.map((id) => geometryOf(id).getAttribute('position').count / 3)),
    };
    this.tracks.add(mesh);
  }

  pressable(): THREE.Object3D[] {
    const meshes: THREE.Object3D[] = [];
    this.group.traverseVisible((object) => {
      if (object instanceof THREE.Mesh) meshes.push(object);
    });
    return meshes;
  }

  dispose(): void {
    this.clear();
    this.lit.traverse(disposeGeometry);
    this.litMaterial.dispose();
    this.materials.forEach((material) => material.dispose());
  }

  private clear(): void {
    this.clearTracks();
    this.ribbons.forEach(({ track, mark }) => (track.dispose(), mark.dispose()));
    this.ribbons.clear();
    this.pieces.traverse(disposeGeometry);
    this.pieces.clear();
    this.markers = [];
  }

  private clearTracks(): void {
    this.tracks.traverse(disposeGeometry);
    this.tracks.clear();
  }

  private bufferStop(
    stop: BufferStopResponse,
    at: (position: TrackPosition) => THREE.Vector3,
  ): THREE.Mesh {
    const towards = sceneDirection(stop.towards);
    const mesh = new THREE.Mesh(
      new THREE.BoxGeometry(BufferStopSize.along, BufferStopSize.high, BufferStopSize.across)
        .rotateY(-Math.atan2(towards.z, towards.x))
        .translate(0, BufferStopSize.high / 2, 0),
      this.material(markerColours.bufferStop),
    );
    mesh.name = 'buffer-stop';
    mesh.userData = { bufferStop: stop };
    mesh.position.copy(at(stop.at));
    return mesh;
  }

  private slab(
    name: string,
    userData: Record<string, unknown>,
    { from, to }: { from: TrackPosition; to: TrackPosition },
    height: number,
    colour: string,
    at: (position: TrackPosition) => THREE.Vector3,
  ): THREE.Mesh {
    const [start, end] = [at(from), at(to)];
    const along = new THREE.Vector3().subVectors(end, start);
    const mesh = new THREE.Mesh(
      new THREE.BoxGeometry(Math.max(along.length(), 1), height, SlabDepth)
        .rotateY(-Math.atan2(along.z, along.x))
        .translate(0, height / 2 + SlabLift, 0),
      this.material(colour),
    );
    mesh.name = name;
    mesh.userData = userData;
    mesh.position.copy(start.add(end).multiplyScalar(0.5));
    return mesh;
  }

  private signal(
    signal: SignalResponse,
    at: (position: TrackPosition) => THREE.Vector3,
  ): { group: THREE.Group; marker: THREE.Mesh } {
    const towards = sceneDirection(signal.towards);
    const foot = footOf(signal, at);
    const post = new THREE.Mesh(
      new THREE.CylinderGeometry(0.15, 0.15, SignalPostHeight).translate(
        0,
        SignalPostHeight / 2,
        0,
      ),
      this.material(SignalPostColour),
    );
    post.name = 'signal-post';
    const marker = new THREE.Mesh(
      new THREE.ConeGeometry(0.7, 1.6, 12).applyQuaternion(
        new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), towards),
      ),
      this.material(signalColours[signal.kind]),
    );
    marker.name = 'signal-marker';
    marker.userData = { signal };
    marker.position.y = SignalPostHeight + 0.5;
    const group = new THREE.Group();
    group.name = 'signal';
    group.userData = { signal, towards };
    group.position.copy(foot);
    group.add(post, marker);
    return { group, marker };
  }

  private material(colour: string): THREE.MeshLambertMaterial {
    const key = `${colour}:${this.faded}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        side: THREE.DoubleSide,
        clippingPlanes: this.clips,
      });
      if (this.faded)
        Object.assign(material, {
          transparent: true,
          opacity: UnconnectedToFactoryOpacity,
          depthWrite: false,
        });
      this.materials.set(key, material);
    }
    return material;
  }
}

function footOf(
  signal: SignalResponse,
  at: (position: TrackPosition) => THREE.Vector3,
): THREE.Vector3 {
  const towards = sceneDirection(signal.towards);
  return at(signal.at).add(
    new THREE.Vector3(-towards.z, 0, towards.x).normalize().multiplyScalar(SignalBesideTrack),
  );
}

function sceneDirection({ x, y, z }: TrackPosition): THREE.Vector3 {
  return new THREE.Vector3(x, z, y).normalize();
}

function pointsOf(track: MapTrack, middle: { x: number; y: number }): THREE.Vector3[] {
  return sampleCurve3d(curveInCentimetres(track.curve)).map(
    (point) => new THREE.Vector3(...toScene(point, middle)),
  );
}

function beside(points: readonly THREE.Vector3[], by: number): THREE.Vector3[] {
  return points.map((point, i) => {
    const along = new THREE.Vector3()
      .subVectors(points[Math.min(i + 1, points.length - 1)], points[Math.max(i - 1, 0)])
      .setY(0)
      .normalize();
    return point.clone().add(new THREE.Vector3(-along.z, 0, along.x).multiplyScalar(by));
  });
}

function ribbon(
  points: readonly THREE.Vector3[],
  width: number,
  lift: number,
): THREE.BufferGeometry {
  const [left, right] = [beside(points, width / 2), beside(points, -width / 2)];
  const positions: number[] = [];
  for (let i = 0; i + 1 < points.length; i++)
    for (const corner of [left[i], left[i + 1], right[i], right[i], left[i + 1], right[i + 1]])
      positions.push(corner.x, corner.y + lift, corner.z);
  const geometry = new THREE.BufferGeometry();
  geometry.setAttribute('position', new THREE.Float32BufferAttribute(positions, 3));
  geometry.computeVertexNormals();
  return geometry;
}
