import { computed, effect, signal, Signal, untracked } from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { RailBuildingResponse } from '../../api/models/rail-building-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { SignalResponse } from '../../api/models/signal-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { Position } from '../../shared/display';
import { loaded } from '../../shared/loaded';
import { railAnalysis } from '../rails/rail-analysis';
import { RailPiece, RailPieceFacts, railPieceText } from '../rails/rail-piece-text';
import { TrackLooks, trackKeyColours, trackLooks } from '../rails/track-looks';
import { markerColours, signalColours } from '../rails/rail-layer';
import { TrainReport, trainRiskDetails, trainsOf } from '../rails/train-risk-details';
import { railDesign } from '../rails/rail-design';
import { DesignRiskDetails, designRiskDetails } from '../risks/design-listing';
import { ShownRisk } from '../risks/risk-details';
import {
  LitPlace,
  RailDesignTabKey,
  RailRiskChoice,
  railRiskChoice,
} from '../rails/rail-risk-choice';
import { pickedColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { Area, buildingBoxes, inArea, inCentimetres, middleOf, toScene } from './area-model';
import { boxGeometry } from './box-geometry';
import { LayerMaterials } from './layer-materials';
import { PressableLayer } from './layers-in-the-scene';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { railsInArea, trainsInArea } from './rails-in-area';
import { litMesh } from './lit-meshes';
import { litRiskInTheScene, RiskToLight } from './lit-risk-in-the-scene';
import { curvePoints, ribbon } from './ribbon';
import { DrawnRoute, RouteDrawing } from './route-drawing';
import { standingTrainInTheScene } from './standing-train-in-the-scene';

export interface RailKey {
  tracks: { colour: string; text: string };
  unused: string;
  signalInError: string;
}

export interface PickedRailPiece {
  title: string;
  status: string | null;
  lines: string[];
  buildable: { id: string; className: string | null } | null;
}

export interface PressedRailPiece {
  kind: 'rail piece';
  piece: PickedRailPiece;
}

export interface RailsInTheScene {
  readonly key: Signal<RailKey | null>;
  readonly designReport: Signal<RailDesignRisksResponse | undefined>;
  readonly designRisksFailed: Signal<string | null>;
  readonly choice: RailRiskChoice;
  readonly chosenDesignRisk: Signal<DesignRiskDetails | null>;
  readonly trainReport: Signal<TrainReport | undefined>;
  readonly trainsFailed: Signal<string | null>;
  readonly chosenTrainRisk: Signal<ShownRisk | null>;
  readonly layer: PressableLayer<ShownRisk, PressedRailPiece>;
  bounds(): THREE.Box3;
}

export interface RailsView {
  snapshot: () => { id: string } | undefined;
  shapes: () => MapRails | undefined;
  footprints: () => FootprintDocument[] | undefined;
  area: () => Area;
  factoryView: () => boolean;
  openTab: () => string | undefined;
  clips: THREE.Plane[];
}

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
const PickedSignalRadius = 1.2;

const noRails: MapRails = { tracks: [], signals: [], bufferStops: [], stations: [] };

export function railsInTheScene(view: RailsView): RailsInTheScene {
  const analysis = railAnalysis(view.snapshot);
  const { answer, designRisks } = analysis;
  const inView = computed(() => railsInArea(view.shapes() ?? noRails, view.area()));
  const looks = computed(() => trackLooks(view.shapes()?.tracks ?? [], analysis.blocks()));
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
  const drawing = new RailDrawing(view.clips);
  const pickedPiece = signal<PieceRef | null>(null);

  effect(() => {
    drawing.place(inView(), view.footprints() ?? [], middleOf(view.area()), view.factoryView());
    untracked(() => drawing.colour(looks(), signalErrors()));
  });
  effect(() => drawing.colour(looks(), signalErrors()));
  const trainReport = computed((): TrainReport | undefined => {
    const rails = loaded(answer);
    return (
      rails && {
        trains: trainsInArea(rails.trains, view.area()),
        riskKinds: rails.trainRiskKinds,
        notChecked: rails.trainRisksNotCheckedBecause,
        allTrains: rails.trains,
      }
    );
  });
  const choice = railRiskChoice({
    snapshot: view.snapshot,
    designRisks: designReport,
    trains: () => trainReport()?.trains,
    openTab: view.openTab,
  });
  const signalErrors = analysis.signalErrors(choice.showUnusedDesignRisks);
  const litRisk = litRiskInTheScene({
    risk: () => {
      const chosen = choice.lit();
      return (
        chosen &&
        riskToLight(chosen.risk, chosen.place, view.shapes() ?? noRails, middleOf(view.area()))
      );
    },
    area: view.area,
  });
  const routes = new RouteDrawing('train-route');
  effect(() => {
    const chosen = choice.lit();
    const report = trainReport();
    routes.place(
      chosen && chosen.tab !== RailDesignTabKey && report
        ? routesOf(chosen.risk, report, inView(), middleOf(view.area()))
        : [],
    );
  });
  const chosenDesignRisk = computed(() => {
    const report = designReport();
    const risk = choice.pickedDesignRisk();
    return report && risk ? designRiskDetails(railDesign, report, risk) : null;
  });
  const chosenTrainRisk = computed(() => {
    const report = trainReport();
    const risk = choice.pickedRisk();
    return report && risk ? trainRiskDetails(report, risk) : null;
  });
  const card = computed((): ShownRisk | null =>
    choice.lit()?.tab === RailDesignTabKey ? chosenDesignRisk() : chosenTrainRisk(),
  );
  return {
    designReport,
    designRisksFailed: analysis.designRisksFailed,
    choice,
    chosenDesignRisk,
    trainReport,
    trainsFailed: analysis.trainsFailed,
    chosenTrainRisk,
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
    bounds: () => {
      const middle = middleOf(view.area());
      return new THREE.Box3().setFromPoints(
        inView().tracks.flatMap((track) => pointsOf(track, middle)),
      );
    },
    layer: {
      drawing: [drawing, ...litRisk.drawing, routes],
      pieces: {
        names: computed(() => [
          { inTheHint: ['rail'], inTheInfo: 'a rail piece', toSee: 'what it is' },
        ]),
        pressed: computed((): PressedRailPiece | null => {
          const ref = pickedPiece();
          const piece =
            ref &&
            described(ref, inView(), {
              tracks: view.shapes()?.tracks ?? [],
              looks: looks(),
              signalErrors: signalErrors(),
            });
          return piece && { kind: 'rail piece', piece };
        }),
        pressable: () => drawing.pressable(),
        pickAt: (hit) => {
          const piece = pieceHit(hit);
          return piece && (() => pickedPiece.set(piece));
        },
        letGo: () => pickedPiece.set(null),
      },
      lit: litRisk.lit,
      card,
    },
  };
}

function riskToLight(
  what: object,
  { tracks, signals, position, standing }: LitPlace,
  rails: MapRails,
  middle: { x: number; y: number },
): RiskToLight {
  return {
    what,
    lines: rails.tracks.filter((track) => tracks.includes(track.id)),
    position,
    pieces: (materials) => [
      ...rails.signals
        .filter((signal) => signals.includes(signal.id))
        .map((signal) => litSignal(signal, middle, materials)),
      ...(standing ? standingTrainInTheScene(rails.tracks, standing, middle, materials) : []),
    ],
  };
}

function litSignal(
  signal: SignalResponse,
  middle: { x: number; y: number },
  materials: LayerMaterials,
): THREE.Mesh {
  const mesh = litMesh(
    new THREE.SphereGeometry(PickedSignalRadius, 12, 8).translate(0, SignalPostHeight + 0.5, 0),
    materials.onTopIn(pickedColour),
  );
  mesh.position.copy(footOf(signal, placeIn(middle)));
  return Object.assign(mesh, { name: 'picked-signal' });
}

function routesOf(
  risk: TrainRiskResponse,
  report: TrainReport,
  drawn: MapRails,
  middle: { x: number; y: number },
): DrawnRoute[] {
  const inView = new Map(drawn.tracks.map((track) => [track.id, track]));
  return trainsOf(report, risk).map(({ id, colour }) => {
    const route = report.allTrains.find((train) => train.id === id)?.legs ?? [];
    return {
      of: id,
      colour,
      lines: [...new Set(route.flatMap((leg) => leg.tracks))]
        .flatMap((track) => inView.get(track) ?? [])
        .map((track) => ({ id: track.id, points: pointsOf(track, middle) })),
    };
  });
}

interface PieceRef {
  kind: 'track' | 'signal' | 'bufferStop' | 'station' | 'platform';
  id: string;
}

function pieceHit(hit: THREE.Intersection): PieceRef | null {
  const track = mergedPieceHit<string>(hit, 'tracks');
  if (track !== null) return { kind: 'track', id: track };
  for (let object: THREE.Object3D | null = hit.object; object; object = object.parent)
    for (const kind of ['signal', 'bufferStop', 'platform', 'station'] as const) {
      const piece: { id: string } | undefined = object.userData[kind];
      if (piece) return { kind, id: piece.id };
    }
  return null;
}

function described(
  piece: PieceRef,
  rails: MapRails,
  facts: RailPieceFacts,
): PickedRailPiece | null {
  const text = (found: RailPiece) => railPieceText(found, facts);
  switch (piece.kind) {
    case 'track': {
      const track = rails.tracks.find((track) => track.id === piece.id);
      return track ? { ...text({ kind: 'track', track }), buildable: null } : null;
    }
    case 'signal': {
      const signal = rails.signals.find((signal) => signal.id === piece.id);
      return signal ? { ...text({ kind: 'signal', signal }), buildable: null } : null;
    }
    case 'bufferStop': {
      const stop = rails.bufferStops.find((stop) => stop.id === piece.id);
      return stop ? { ...text({ kind: 'bufferStop', stop }), buildable: null } : null;
    }
    case 'station': {
      const station = rails.stations.find((station) => station.id === piece.id);
      return station
        ? { ...text({ kind: 'station', station }), buildable: buildableOf(station) }
        : null;
    }
    case 'platform': {
      const station = rails.stations.find((station) =>
        station.platforms.some((platform) => platform.id === piece.id),
      );
      const platform = station?.platforms.find((platform) => platform.id === piece.id);
      return station && platform
        ? { ...text({ kind: 'platform', station, platform }), buildable: buildableOf(platform) }
        : null;
    }
  }
}

function buildableOf(pressed: {
  id: string;
  building: RailBuildingResponse | null;
}): PickedRailPiece['buildable'] {
  return { id: pressed.id, className: pressed.building?.className ?? null };
}

class RailDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'rails' });
  private readonly tracks = Object.assign(new THREE.Group(), { name: 'tracks' });
  private readonly pieces = Object.assign(new THREE.Group(), { name: 'rail-pieces' });
  private readonly materials: LayerMaterials;
  private ribbons = new Map<string, { track: THREE.BufferGeometry; mark: THREE.BufferGeometry }>();
  private markers: THREE.Mesh[] = [];
  private faded = false;

  constructor(clips: THREE.Plane[]) {
    this.materials = new LayerMaterials(clips);
    this.group.add(this.tracks, this.pieces);
  }

  place(
    rails: MapRails,
    footprints: FootprintDocument[],
    middle: { x: number; y: number },
    faded: boolean,
  ): void {
    this.clear();
    this.faded = faded;
    const at = placeIn(middle);
    const footprintOf = new Map(footprints.map((footprint) => [footprint.id, footprint]));
    const stationPiece = (
      name: string,
      userData: Record<string, unknown>,
      piece: { from: TrackPosition; to: TrackPosition; building: RailBuildingResponse | null },
      slabHeight: number,
      colour: string,
    ) =>
      piece.building && footprintOf.has(piece.building.className)
        ? this.building(name, userData, piece.building, footprintOf, colour, middle)
        : this.slab(name, userData, piece, slabHeight, colour, at);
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
        stationPiece('station', { station }, station, StationHeight, markerColours.station),
        ...station.platforms
          .filter((platform) => platform.kind === 'empty')
          .map((platform) =>
            stationPiece(
              'platform',
              { platform, station },
              platform,
              PlatformHeight,
              markerColours.empty,
            ),
          ),
      ]),
    ];
    if (pieces.length > 0) this.pieces.add(...pieces);
  }

  colour(looks: TrackLooks, signalErrors: ReadonlyMap<string, readonly string[]>): void {
    for (const marker of this.markers) {
      const signal: SignalResponse = marker.userData['signal'];
      marker.material = this.shaded(
        signalErrors.has(signal.id) ? signalColours.inError : signalColours[signal.kind],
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
    const mesh = mergedPieces(ids.map(geometryOf), this.shaded(colour), { tracks: ids });
    mesh.name = name;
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
    this.materials.dispose();
  }

  private clear(): void {
    this.clearTracks();
    this.ribbons.forEach(({ track, mark }) => (track.dispose(), mark.dispose()));
    this.ribbons.clear();
    this.pieces.traverse(disposeGeometry);
    this.pieces.clear();
    this.markers = [];
  }

  private shaded(colour: string): THREE.MeshLambertMaterial {
    return this.materials.shadedIn(colour, this.faded);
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
      this.shaded(markerColours.bufferStop),
    );
    mesh.name = 'buffer-stop';
    mesh.userData = { bufferStop: stop };
    mesh.position.copy(at(stop.at));
    return mesh;
  }

  private building(
    name: string,
    userData: Record<string, unknown>,
    building: RailBuildingResponse,
    footprints: ReadonlyMap<string, FootprintDocument>,
    colour: string,
    middle: { x: number; y: number },
  ): THREE.Mesh {
    const at = (position: Position) => new THREE.Vector3(...toScene(position, middle));
    const mesh = new THREE.Mesh(
      mergeGeometries(
        buildingBoxes({ ...building, position: inCentimetres(building.position) }, footprints).map(
          (box) => boxGeometry(box, at),
        ),
      ),
      this.shaded(colour),
    );
    mesh.name = name;
    mesh.userData = userData;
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
      this.shaded(colour),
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
      this.shaded(SignalPostColour),
    );
    post.name = 'signal-post';
    const marker = new THREE.Mesh(
      new THREE.ConeGeometry(0.7, 1.6, 12).applyQuaternion(
        new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), towards),
      ),
      this.shaded(signalColours[signal.kind]),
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
}

function placeIn(middle: { x: number; y: number }): (position: TrackPosition) => THREE.Vector3 {
  return (position) => new THREE.Vector3(...toScene(inCentimetres(position), middle));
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
  return curvePoints(track.curve, middle);
}
