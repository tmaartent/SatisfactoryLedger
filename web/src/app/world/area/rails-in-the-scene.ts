import {
  computed,
  effect,
  linkedSignal,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { BufferStopResponse } from '../../api/models/buffer-stop-response';
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { RailBuildingResponse } from '../../api/models/rail-building-response';
import { StationResponse } from '../../api/models/station-response';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { SignalResponse } from '../../api/models/signal-response';
import { TrackPosition } from '../../api/models/track-position';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { Position } from '../../shared/display';
import { loaded } from '../../shared/loaded';
import { railAnalysis, trainChoice } from '../rails/rail-analysis';
import { TrackLooks, trackKeyColours, trackLooks } from '../rails/track-looks';
import { markerColours, signalColours } from '../rails/rail-layer';
import { carColours, standingCars, sticksOutText } from '../rails/standing-train';
import { spanLine } from '../rails/track-span';
import {
  TrainReport,
  TrainRiskDetails,
  trainRiskDetails,
  trainsOf,
} from '../rails/train-risk-details';
import {
  railDesignChoice,
  RailDesignDetails,
  railDesignDetails,
} from '../rails/rail-design-listing';
import { disposeGeometry, Press, ScreenPoint, Stage } from '../stage/stage';
import {
  Area,
  buildingBoxes,
  inArea,
  inCentimetres,
  sampleCurve3d,
  toScene,
  UnconnectedToFactoryOpacity,
} from './area-model';
import { boxGeometry } from './box-geometry';
import { pieceAt, pieceStarts } from './merged-pieces';
import { curveInCentimetres, railsInArea, trainsInArea } from './rails-in-area';
import { RailChoice } from './see-in-3d';

export interface RailKey {
  tracks: { colour: string; text: string };
  unused: string;
  signalInError: string;
}

export interface RailPiece {
  title: string;
  status: string | null;
  lines: string[];
  buildable: { id: string; className: string | null } | null;
}

export interface RiskCard extends TrainRiskDetails, ScreenPoint {}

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
  readonly trainReport: Signal<TrainReport | undefined>;
  readonly trainsFailed: Signal<string | null>;
  readonly chosenTrain: WritableSignal<string | null>;
  readonly pickedTrainRisk: WritableSignal<TrainRiskResponse | null>;
  readonly chosenTrainRisk: Signal<TrainRiskDetails | null>;
  readonly picked: Signal<RailPiece | null>;
  readonly card: Signal<RiskCard | null>;
  pointAt(pointer: (Pick<Press, 'hits'> & ScreenPoint) | null): boolean;
  hitBy(press: Pick<Press, 'hits'>): RailHit | null;
  letGo(): void;
  choose(choice: RailChoice): void;
  bounds(): THREE.Box3;
  attach(stage: Pick<Stage, 'scene'>): void;
  dispose(): void;
}

export interface RailsView {
  snapshot: () => { id: string } | undefined;
  shapes: () => MapRails | undefined;
  footprints: () => FootprintDocument[] | undefined;
  area: () => Area;
  factoryView: () => boolean;
  openTab: () => string | undefined;
  frame: (box: THREE.Box3) => void;
  areaFramed: () => boolean;
  defining: () => boolean;
  clips: THREE.Plane[];
}

const RailDesignTab = 'rail-design';
const TrainsTab = 'trains';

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
const RouteWidth = 1.5;
const RouteLift = 1.2;
const RouteRenderOrder = 11;
const CarWidth = 2.8;
const CarLift = 1.6;
const CarRenderOrder = 12;
const LabelLift = 7;
const LabelSize = { width: 24, height: 4 };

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
  const designChoice = railDesignChoice(designReport);
  const signalsInError = analysis.signalsInError(designChoice.showUnused);
  const drawing = new RailDrawing(view.clips);
  const pickedPiece = signal<PieceRef | null>(null);

  const place = () => {
    drawing.place(inView(), view.footprints() ?? [], middleOf(view.area()), view.factoryView());
    untracked(() => drawing.colour(looks(), signalsInError()));
  };
  effect(place);
  effect(() => drawing.colour(looks(), signalsInError()));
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
  const { chosenTrain, pickedTrainRisk } = trainChoice();
  const lit = computed((): { source: object; risk: LitRisk } | null => {
    const tab = view.openTab();
    if (tab === RailDesignTab) {
      const risk = designChoice.picked();
      return risk && { source: risk, risk: { ...risk, routes: [] } };
    }
    const risk = tab === TrainsTab ? pickedTrainRisk() : null;
    const report = trainReport();
    if (!risk || !report) return null;
    return { source: risk, risk: litTrainRisk(risk, report, inView()) };
  });
  const chosenDesignRisk = computed(() => {
    const report = designReport();
    const risk = designChoice.picked();
    return report && risk ? railDesignDetails(report, risk) : null;
  });
  const chosenTrainRisk = computed(() => {
    const report = trainReport();
    const risk = pickedTrainRisk();
    return report && risk ? trainRiskDetails(report, risk) : null;
  });
  const cardAt = linkedSignal<object | null, ScreenPoint | null>({
    source: () => lit()?.source ?? null,
    computation: () => null,
  });
  const card = computed((): RiskCard | null => {
    const at = cardAt();
    if (!at || !lit()) return null;
    const design = chosenDesignRisk();
    const details =
      view.openTab() === RailDesignTab
        ? design && { ...design, sticksOut: null, trains: [] }
        : chosenTrainRisk();
    return details && { ...details, x: at.x, y: at.y };
  });
  let framed: object | null = null;
  effect(() => {
    const chosen = lit();
    const bounds = drawing.highlight(
      view.shapes() ?? noRails,
      chosen?.risk ?? null,
      middleOf(view.area()),
    );
    if (!view.areaFramed()) return;
    if (chosen && bounds && chosen.source !== framed) untracked(() => view.frame(bounds));
    framed = bounds ? (chosen?.source ?? null) : null;
  });
  const named = signal<RailChoice | null>(null);
  effect(() => {
    const choice = named();
    if (!choice) return;
    const names = (risk: RailDesignRiskResponse | TrainRiskResponse) =>
      risk.kind === choice.kind && risk.sitsAt === choice.sitsAt;
    if (choice.tab === RailDesignTab) {
      const report = designReport();
      if (!report) return;
      const risk = report.risks.find(names) ?? null;
      untracked(() => {
        if (risk?.unused) designChoice.showUnused.set(true);
        designChoice.picked.set(risk);
      });
    } else {
      const report = trainReport();
      if (!report) return;
      const holding = report.trains.filter((train) => train.risks.some(names));
      const train = holding.find((train) => train.id === choice.train) ?? holding.at(0);
      untracked(() => {
        chosenTrain.set(train?.id ?? null);
        pickedTrainRisk.set(train?.risks.find(names) ?? null);
      });
    }
    named.set(null);
  });

  return {
    designReport,
    designRisksFailed: analysis.designRisksFailed,
    showUnusedDesignRisks: designChoice.showUnused,
    pickedDesignRisk: designChoice.picked,
    chosenDesignRisk,
    trainReport,
    trainsFailed: analysis.trainsFailed,
    chosenTrain,
    pickedTrainRisk,
    chosenTrainRisk,
    card,
    pointAt: (pointer) => {
      if (!pointer || !lit() || view.defining()) {
        cardAt.set(null);
        return false;
      }
      drawing.group.updateMatrixWorld(true);
      const over = pointer.hits(drawing.litPlace()).length > 0;
      cardAt.set(over ? { x: pointer.x, y: pointer.y } : null);
      return over;
    },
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
      return piece && described(piece, inView(), looks(), signalsInError());
    }),
    hitBy: (press) => {
      if (view.defining()) return null;
      drawing.group.updateMatrixWorld(true);
      const hit = press
        .hits(drawing.pressable())
        .find((hit) => view.clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
      const piece = hit && pieceHit(hit);
      return piece ? { metresFromCamera: hit.distance, pick: () => pickedPiece.set(piece) } : null;
    },
    letGo: () => pickedPiece.set(null),
    choose: (choice) => named.set(choice),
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

interface LitRisk {
  tracks: string[];
  signals: string[];
  position: TrackPosition | null;
  standing?: TrainStandingResponse | null;
  routes: { train: string; colour: string; tracks: string[] }[];
}

function litTrainRisk(risk: TrainRiskResponse, report: TrainReport, drawn: MapRails): LitRisk {
  const inView = new Set(drawn.tracks.map((track) => track.id));
  return {
    tracks: risk.tracks,
    signals: risk.site === 'signal' ? [risk.sitsAt] : [],
    position: risk.position,
    standing: risk.standing,
    routes: trainsOf(report, risk).map(({ id, colour }) => {
      const route = report.allTrains.find((train) => train.id === id)?.legs ?? [];
      return {
        train: id,
        colour,
        tracks: [
          ...new Set(route.flatMap((leg) => leg.tracks).filter((track) => inView.has(track))),
        ],
      };
    }),
  };
}

interface PieceRef {
  kind: 'track' | 'signal' | 'bufferStop' | 'station' | 'platform';
  id: string;
}

function pieceHit(hit: THREE.Intersection): PieceRef | null {
  const tracks: string[] | undefined = hit.object.userData['tracks'];
  if (tracks && hit.faceIndex != null)
    return { kind: 'track', id: tracks[pieceAt(hit.object.userData['starts'], hit.faceIndex)] };
  for (let object: THREE.Object3D | null = hit.object; object; object = object.parent)
    for (const kind of ['signal', 'bufferStop', 'platform', 'station'] as const) {
      const piece: { id: string } | undefined = object.userData[kind];
      if (piece) return { kind, id: piece.id };
    }
  return null;
}

const signalNames = { block: 'Block signal', path: 'Path signal' };

function described(
  piece: PieceRef,
  rails: MapRails,
  looks: TrackLooks,
  signalsInError: ReadonlySet<string>,
): RailPiece | null {
  switch (piece.kind) {
    case 'track': {
      const track = rails.tracks.find((track) => track.id === piece.id);
      if (!track) return null;
      return {
        title: 'Track',
        status: null,
        lines: [`${Math.round(track.lengthMetres)} m long`, ...blockAndNetwork(track, looks)],
        buildable: null,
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
        buildable: null,
      };
    }
    case 'bufferStop': {
      const stop = rails.bufferStops.find((stop) => stop.id === piece.id);
      const track = stop && trackEndingAt(stop.at, rails.tracks);
      if (!track) return null;
      return {
        title: 'Buffer stop',
        status: null,
        lines: [
          `Closes the end of a ${Math.round(track.lengthMetres)} m track`,
          ...blockAndNetwork(track, looks),
        ],
        buildable: null,
      };
    }
    case 'station': {
      const station = rails.stations.find((station) => station.id === piece.id);
      if (!station) return null;
      return { title: 'Train station', ...stationAndPlatforms(station, station) };
    }
    case 'platform': {
      const station = rails.stations.find((station) =>
        station.platforms.some((platform) => platform.id === piece.id),
      );
      const platform = station?.platforms.find((platform) => platform.id === piece.id);
      if (!station || !platform) return null;
      return { title: 'Empty platform', ...stationAndPlatforms(station, platform) };
    }
  }
}

function stationAndPlatforms(
  station: StationResponse,
  pressed: { id: string; building: RailBuildingResponse | null },
): Omit<RailPiece, 'title'> {
  const kinds = station.platforms.map((platform) => platform.kind).join(', ');
  return {
    status: null,
    lines: [station.name, kinds ? `Platforms in their row: ${kinds}` : 'No platforms'],
    buildable: { id: pressed.id, className: pressed.building?.className ?? null },
  };
}

function blockAndNetwork(track: MapTrack, looks: TrackLooks): string[] {
  const look = looks.of(track.id);
  return [
    look.block === null
      ? (looks.legend ?? 'In no block')
      : `${look.pathBlock ? 'Path block' : 'Block'} ${look.block + 1}`,
    looks.network(track.id).text,
  ];
}

function trackEndingAt(place: TrackPosition, tracks: MapTrack[]): MapTrack | undefined {
  const apart = (end: TrackPosition) =>
    Math.hypot(end.x - place.x, end.y - place.y, end.z - place.z);
  const nearestEnd = (track: MapTrack) =>
    Math.min(
      ...[track.curve[0], track.curve[track.curve.length - 1]].map((point) =>
        apart(point.location),
      ),
    );
  return tracks
    .filter((track) => track.curve.length > 0)
    .reduce<MapTrack | undefined>(
      (nearest, track) => (!nearest || nearestEnd(track) < nearestEnd(nearest) ? track : nearest),
      undefined,
    );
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
  private readonly basicMaterials = new Map<string, THREE.MeshBasicMaterial>();
  private ribbons = new Map<string, { track: THREE.BufferGeometry; mark: THREE.BufferGeometry }>();
  private markers: THREE.Mesh[] = [];
  private faded = false;

  constructor(private readonly clips: THREE.Plane[]) {
    this.group.add(this.tracks, this.pieces, this.lit);
  }

  highlight(
    rails: MapRails,
    risk: LitRisk | null,
    middle: { x: number; y: number },
  ): THREE.Box3 | null {
    this.lit.traverse(disposeGeometry);
    this.lit.traverse((object) => {
      if (object instanceof THREE.Sprite) {
        object.material.map?.dispose();
        object.material.dispose();
      }
    });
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
    if (risk.standing) this.standingTrain(rails, risk.standing, middle);
    if (this.lit.children.length === 0) return null;
    this.lit.updateMatrixWorld(true);
    const bounds = new THREE.Box3().setFromObject(this.lit);
    const byId = new Map(rails.tracks.map((track) => [track.id, track]));
    for (const route of risk.routes) {
      const onRoute = route.tracks.flatMap((id) => byId.get(id) ?? []);
      if (onRoute.length === 0) continue;
      const mesh = new THREE.Mesh(
        mergeGeometries(
          onRoute.map((track) => ribbon(pointsOf(track, middle), RouteWidth, RouteLift)),
        ),
        this.basic(route.colour),
      );
      Object.assign(mesh, {
        name: 'train-route',
        userData: { train: route.train, tracks: route.tracks },
        renderOrder: RouteRenderOrder,
      });
      this.lit.add(mesh);
    }
    return bounds;
  }

  private standingTrain(
    rails: MapRails,
    standing: TrainStandingResponse,
    middle: { x: number; y: number },
  ): void {
    const byId = new Map(rails.tracks.map((track) => [track.id, track]));
    const lineOf = (span: { track: string; from: number; to: number }) => {
      const track = byId.get(span.track);
      if (!track) return [];
      const line = pointsOf(track, middle).map((point) => point.toArray());
      return spanLine(line, track.lengthMetres, span.from, span.to).map(
        ([x, y, z]) => new THREE.Vector3(x, y, z),
      );
    };
    for (const car of standingCars(standing)) {
      const line = lineOf(car.span);
      if (line.length < 2) continue;
      const mesh = new THREE.Mesh(
        ribbon(line, CarWidth, CarLift),
        this.basic(carColours[car.kind]),
      );
      Object.assign(mesh, {
        name: 'standing-car',
        userData: { car: car.car, kind: car.kind },
        renderOrder: CarRenderOrder,
      });
      this.lit.add(mesh);
    }
    const rearmost = standing.tail.at(-1);
    const at = rearmost && lineOf(rearmost)[0];
    if (at) {
      const label = textLabel(sticksOutText(standing));
      label.position.copy(at).add(new THREE.Vector3(0, LabelLift, 0));
      this.lit.add(label);
    }
  }

  private basic(colour: string): THREE.MeshBasicMaterial {
    let material = this.basicMaterials.get(colour);
    if (!material) {
      material = new THREE.MeshBasicMaterial({
        color: colour,
        side: THREE.DoubleSide,
        depthTest: false,
      });
      this.basicMaterials.set(colour, material);
    }
    return material;
  }

  place(
    rails: MapRails,
    footprints: FootprintDocument[],
    middle: { x: number; y: number },
    faded: boolean,
  ): void {
    this.clear();
    this.faded = faded;
    const at = (position: TrackPosition) =>
      new THREE.Vector3(...toScene(inCentimetres(position), middle));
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

  litPlace(): THREE.Object3D[] {
    return this.lit.children.filter(
      (object) => object instanceof THREE.Mesh && object.name !== 'train-route',
    );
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
    this.basicMaterials.forEach((material) => material.dispose());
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
      mergeGeometries(buildingBoxes(building, footprints).map((box) => boxGeometry(box, at))),
      this.material(colour),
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

function drawingContextOf(canvas: HTMLCanvasElement): CanvasRenderingContext2D | null {
  try {
    return canvas.getContext('2d');
  } catch {
    return null;
  }
}

function textLabel(text: string): THREE.Sprite {
  const canvas = document.createElement('canvas');
  Object.assign(canvas, { width: 512, height: 85 });
  const context = drawingContextOf(canvas);
  if (context) {
    context.fillStyle = 'rgba(33, 33, 33, 0.85)';
    context.fillRect(0, 0, canvas.width, canvas.height);
    Object.assign(context, {
      fillStyle: '#ffffff',
      font: '600 40px Roboto, sans-serif',
      textAlign: 'center',
      textBaseline: 'middle',
    });
    context.fillText(text, canvas.width / 2, canvas.height / 2);
  }
  const label = new THREE.Sprite(
    new THREE.SpriteMaterial({
      map: context ? new THREE.CanvasTexture(canvas) : null,
      depthTest: false,
    }),
  );
  Object.assign(label, {
    name: 'standing-train-label',
    userData: { text },
    renderOrder: CarRenderOrder,
  });
  label.scale.set(LabelSize.width, LabelSize.height, 1);
  return label;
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
