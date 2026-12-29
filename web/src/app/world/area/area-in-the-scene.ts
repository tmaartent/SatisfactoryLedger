import { computed, effect, signal, Signal, untracked, WritableSignal } from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { FactoryPreview } from '../../api/models/factory-preview';
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapConveyor } from '../../api/models/map-conveyor';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { Position } from '../../shared/display';
import { MachineStatus, buildingColour, conveyorColours, conveyorLook } from '../piece-colour';
import { emptyGroup, Press, ScreenPoint, Stage } from '../stage/stage';
import { NamedPieces } from './layers-in-the-scene';
import {
  Area,
  buildingBoxes,
  curveInArea,
  inArea,
  middleOf,
  sampleCurve3d,
  toScene,
  UnconnectedToFactoryOpacity,
} from './area-model';
import { boxGeometry, tubeGeometry } from './box-geometry';
import { MachineOwner, machineOwners, TracedFactory } from './factory-outlines';
import { handoverPoint } from './factory-preview';
import { FloorsShown } from './foundations-prototype';
import { pointsToFrame } from './framing';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { choosableAsFactoryMachine } from './selection';

export interface AreaBuilding {
  id: string;
  className: string;
  kind: 'machine' | 'provider' | 'logistics' | 'consumer';
  position: Position;
  yaw: number;
  recipe?: string | null;
  inputContents?: Record<string, number> | null;
  outputContents?: Record<string, number> | null;
  contents?: Record<string, number> | null;
  isGenerator?: boolean;
}

interface AreaHit {
  building: AreaBuilding | null;
  conveyor: MapConveyor | null;
  metresFromCamera: number;
}

export interface PressedPiece {
  metresFromCamera: number;
  pick(): void;
}

export interface AreaInTheScene {
  readonly clips: THREE.Plane[];
  readonly framed: Signal<boolean>;
  readonly heights: Signal<{ low: number; high: number }>;
  readonly cutOff: WritableSignal<number | null>;
  readonly floorsShown: WritableSignal<FloorsShown | null>;
  readonly areaClips: THREE.Plane[];
  readonly selected: Signal<AreaBuilding | null>;
  readonly selectedConveyor: Signal<MapConveyor | null>;
  readonly names: readonly NamedPieces[];
  at(position: Position): THREE.Vector3;
  machinesOnScreen(): (ScreenPoint & { id: string })[];
  hitBy(press: Pick<Press, 'hits'>): PressedPiece | null;
  letGo(): void;
  select(conveyorId: string): void;
  attach(stage: Pick<Stage, 'scene' | 'onScreen'>): void;
  dispose(): void;
}

interface Finding {
  readonly id: string;
  readonly limit: MachineStatus;
}

export interface AnalysisOfTheArea {
  readonly machines: readonly Finding[];
  readonly generators: readonly Finding[];
  readonly bottlenecks: readonly { readonly id: string }[];
}

export interface AreaView {
  world: () => WorldMapResponse | undefined;
  area: () => Area;
  buildings: () => AreaBuilding[];
  analysis: () => AnalysisOfTheArea | undefined;
  factories: () => readonly TracedFactory[] | undefined;
  connected: () => ReadonlySet<string> | null;
  defining: () => boolean;
  chosen: () => ReadonlySet<string>;
  preview: () => FactoryPreview | undefined;
  frame: (box: THREE.Box3, minimumAcross: number) => void;
  besideBuildingsAndBelts: () => readonly THREE.Box3[];
}

const AreaMinimumAcrossMetres = 20;

export const FocusedPartMinimumAcrossMetres = 45;

export function areaInTheScene(view: AreaView): AreaInTheScene {
  const drawing = new AreaDrawing();
  const framed = signal(false);
  const cutOff = signal<number | null>(null);
  const floorsShown = signal<FloorsShown | null>(null);
  const owned = computed(() => new Set(view.preview()?.logistics ?? []));
  const selected = signal<AreaBuilding | null>(null);
  const selectedConveyor = signal<MapConveyor | null>(null);
  const glowing = computed(() => (view.defining() ? null : (selected()?.id ?? null)));
  let stage: Pick<Stage, 'scene' | 'onScreen'> | undefined;
  const findings = computed(() => {
    const analysis = view.analysis();
    const all = [...(analysis?.machines ?? []), ...(analysis?.generators ?? [])];
    return new Map(all.map((finding) => [finding.id, finding]));
  });
  const owners = computed(() => machineOwners(view.factories() ?? []));
  const bottlenecks = computed(
    () => new Set((view.analysis()?.bottlenecks ?? []).map((bottleneck) => bottleneck.id)),
  );

  const draw = () => {
    const world = view.world();
    const area = view.area();
    const connected = view.connected();
    const faded = (id: string) => connected !== null && !connected.has(id);
    const looks = {
      findings: findings(),
      owners: owners(),
      bottlenecks: bottlenecks(),
      faded,
    };
    const buildings = view.buildings();
    if (!stage || !world) return;

    drawing.draw(world, area, buildings, looks);
    if (!untracked(framed)) framed.set(frameTheArea(world.conveyors, area));
    untracked(() => {
      drawing.cutOff(cutOff(), floorsShown());
      drawing.paint(glowing(), view.chosen(), owned());
    });
  };

  const frameTheArea = (conveyors: MapConveyor[], area: Area): boolean => {
    const bounds = drawing.buildingBounds();
    if (bounds.isEmpty())
      for (const point of pointsToFrame(
        conveyors.map((conveyor) => conveyor.curve),
        area,
      ))
        bounds.expandByPoint(sceneAt(area, point));
    const drawn = bounds.isEmpty()
      ? view.besideBuildingsAndBelts().find((box) => !box.isEmpty())
      : bounds;
    if (!drawn) return false;
    view.frame(drawn, AreaMinimumAcrossMetres);
    return true;
  };

  effect(draw);
  effect(() => drawing.cutOff(cutOff(), floorsShown()));
  effect(() => drawing.paint(glowing(), view.chosen(), owned()));
  effect(() => {
    const conveyor = selectedConveyor();
    const area = view.area();
    drawing.drawSelected(view.defining() ? null : conveyor, area);
  });
  const named = signal<string | null>(null);
  effect(() => {
    const id = named();
    const world = view.world();
    if (!id || !world) return;
    const conveyor = world.conveyors.find((found) => found.id === id) ?? null;
    untracked(() => selectedConveyor.set(conveyor));
    if (!conveyor || !framed()) return;
    const area = view.area();
    const bounds = new THREE.Box3().setFromPoints(
      sampleCurve3d(conveyor.curve).map((p) => sceneAt(area, p)),
    );
    untracked(() => {
      view.frame(bounds, FocusedPartMinimumAcrossMetres);
      named.set(null);
    });
  });
  effect(() => {
    const preview = view.preview();
    const world = view.world();
    drawing.drawPreview(preview, world, view.area(), view.buildings());
  });

  return {
    clips: drawing.clips,
    framed,
    heights: computed(() => {
      const zs = view.buildings().map((b) => b.position.z / 100);
      return zs.length
        ? { low: Math.floor(Math.min(...zs)), high: Math.ceil(Math.max(...zs)) }
        : { low: 0, high: 0 };
    }),
    cutOff,
    floorsShown,
    areaClips: drawing.bounds,
    selected,
    selectedConveyor,
    names: [
      {
        inTheHint: ['building'],
        inTheInfo: 'a machine',
        toSee: 'its recipe, what it holds, and why it runs as it does',
      },
      {
        inTheHint: ['belt', 'pipe', 'lift'],
        inTheInfo: 'a belt, pipe or lift',
        toSee: "what's on it",
      },
    ],
    at: (position) => sceneAt(view.area(), position),
    machinesOnScreen: () => (stage ? drawing.machinesOnScreen(stage) : []),
    hitBy: (press) => {
      const hit = drawing.hitBy(press);
      return (
        hit && {
          metresFromCamera: hit.metresFromCamera,
          pick: () => {
            selected.set(hit.building);
            selectedConveyor.set(hit.conveyor);
          },
        }
      );
    },
    letGo: () => {
      selected.set(null);
      selectedConveyor.set(null);
    },
    select: (conveyorId) => named.set(conveyorId),
    attach: (target) => {
      stage = target;
      target.scene.add(drawing.content, drawing.previewLayer, drawing.selectionLayer);
      untracked(draw);
    },
    dispose: () => drawing.dispose(),
  };
}

function sceneAt(area: Area, position: Position): THREE.Vector3 {
  return new THREE.Vector3(...toScene(position, middleOf(area)));
}

interface Looks {
  findings: ReadonlyMap<string, { limit: MachineStatus }>;
  owners: ReadonlyMap<string, MachineOwner>;
  bottlenecks: ReadonlySet<string>;
  faded: (id: string) => boolean;
}

class AreaDrawing {
  readonly content = Object.assign(new THREE.Group(), { name: 'area' });
  readonly previewLayer = Object.assign(new THREE.Group(), { name: 'factory-preview' });
  readonly selectionLayer = Object.assign(new THREE.Group(), { name: 'selected-conveyor' });
  private readonly clip = new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity);
  private readonly lowClip = new THREE.Plane(new THREE.Vector3(0, 1, 0), Infinity);
  readonly bounds = [
    new THREE.Vector3(1, 0, 0),
    new THREE.Vector3(-1, 0, 0),
    new THREE.Vector3(0, 1, 0),
    new THREE.Vector3(0, -1, 0),
    new THREE.Vector3(0, 0, 1),
    new THREE.Vector3(0, 0, -1),
  ].map((normal) => new THREE.Plane(normal, Infinity));
  readonly clips = [this.clip, this.lowClip, ...this.bounds];
  private readonly materials = new Map<string, THREE.MeshLambertMaterial>();
  private readonly outlineMaterials = new Map<string, THREE.LineBasicMaterial>();
  private readonly highlightMaterial = new THREE.MeshLambertMaterial({
    color: '#ffffff',
    emissive: '#ffd54f',
    emissiveIntensity: 0.6,
    side: THREE.DoubleSide,
  });
  private readonly highlightTubeMaterial = new THREE.MeshLambertMaterial({
    color: '#ffffff',
    emissive: '#ffd54f',
    emissiveIntensity: 0.6,
    side: THREE.DoubleSide,
    clippingPlanes: this.clips,
  });
  private readonly chosenMaterial = new THREE.MeshLambertMaterial({
    color: '#42a5f5',
    emissive: '#1565c0',
    emissiveIntensity: 0.5,
    side: THREE.DoubleSide,
  });
  private readonly ownedMaterial = new THREE.MeshLambertMaterial({
    color: '#26a69a',
    emissive: '#00695c',
    emissiveIntensity: 0.5,
    side: THREE.DoubleSide,
    clippingPlanes: this.clips,
  });
  private readonly outputMarker = new THREE.MeshLambertMaterial({
    color: '#66bb6a',
    emissive: '#2e7d32',
    emissiveIntensity: 0.6,
    clippingPlanes: this.clips,
  });
  private readonly inputMarker = new THREE.MeshLambertMaterial({
    color: '#ffa726',
    emissive: '#e65100',
    emissiveIntensity: 0.6,
    clippingPlanes: this.clips,
  });
  private readonly markerGeometry = new THREE.SphereGeometry(1.2, 12, 8);

  draw(world: WorldMapResponse, area: Area, buildings: AreaBuilding[], looks: Looks): void {
    emptyGroup(this.content);
    this.clipToArea(area, middleOf(area));
    const footprints = new Map(
      world.footprints.map((footprint): [string, FootprintDocument] => [footprint.id, footprint]),
    );
    const at = (p: Position) => sceneAt(area, p);

    for (const building of buildings) {
      const status = looks.findings.get(building.id)?.limit;
      const colour = buildingColour(building.kind, status, '3d');
      const boxes = buildingBoxes(building, footprints);
      const geometry = mergeGeometries(boxes.map((box) => boxGeometry(box, at)));
      const material = this.material(colour, false, looks.faded(building.id));
      const mesh = new THREE.Mesh(geometry, material);
      const top = Math.max(...boxes.flat().map((corner) => corner.z)) / 100;
      mesh.userData = { building, material, z: building.position.z / 100, top };
      const owner = looks.owners.get(building.id)?.owner;
      if (owner)
        mesh.add(
          new THREE.LineSegments(
            new THREE.EdgesGeometry(geometry),
            this.outlineMaterial(owner.colour, looks.faded(building.id)),
          ),
        );
      this.content.add(mesh);
    }

    const tubes = new Map<
      string,
      { conveyors: MapConveyor[]; geometries: THREE.BufferGeometry[] }
    >();
    for (const conveyor of world.conveyors) {
      if (conveyor.curve.length < 2 || !curveInArea(conveyor.curve, area)) continue;
      const base = Math.floor(Math.min(...sampleCurve3d(conveyor.curve).map((p) => p.z)) / 100);
      const tubeColour =
        conveyorColours[conveyorLook(conveyor, looks.bottlenecks.has(conveyor.id))];
      const key = `${tubeColour}:${base}:${looks.faded(conveyor.id)}`;
      const group = tubes.get(key) ?? { conveyors: [], geometries: [] };
      group.conveyors.push(conveyor);
      group.geometries.push(tubeGeometry(conveyor, at, 0));
      tubes.set(key, group);
    }
    for (const [key, { conveyors, geometries }] of tubes) {
      const [colour, base, fade] = key.split(':');
      this.content.add(
        mergedPieces(geometries, this.material(colour, true, fade === 'true'), {
          z: Number(base),
          conveyors,
        }),
      );
    }
  }

  drawPreview(
    preview: FactoryPreview | undefined,
    world: WorldMapResponse | undefined,
    area: Area,
    buildings: AreaBuilding[],
  ): void {
    emptyGroup(this.previewLayer, this.markerGeometry);
    if (!preview || !world) return;

    const at = (p: Position) => sceneAt(area, p);
    const owned = new Set(preview.logistics);
    const tubes: THREE.BufferGeometry[] = [];
    for (const conveyor of world.conveyors) {
      if (
        !owned.has(conveyor.id) ||
        conveyor.curve.length < 2 ||
        !curveInArea(conveyor.curve, area)
      )
        continue;
      tubes.push(tubeGeometry(conveyor, at, 0.1));
    }
    if (tubes.length > 0)
      this.previewLayer.add(new THREE.Mesh(mergeGeometries(tubes), this.ownedMaterial));

    const conveyors = new Map(world.conveyors.map((conveyor) => [conveyor.id, conveyor]));
    const positions = new Map(buildings.map((building) => [building.id, building.position]));
    const lines = [
      [preview.outputs, 'output', this.outputMarker],
      [preview.inputs, 'input', this.inputMarker],
    ] as const;
    for (const [connections, direction, material] of lines) {
      for (const connection of connections) {
        const point = handoverPoint(
          connection,
          direction,
          (id) => conveyors.get(id),
          (id) => positions.get(id),
        );
        if (!point || !inArea(point, area)) continue;
        const marker = new THREE.Mesh(this.markerGeometry, material);
        marker.position.copy(at(point));
        this.previewLayer.add(marker);
      }
    }
  }

  drawSelected(conveyor: MapConveyor | null, area: Area): void {
    emptyGroup(this.selectionLayer);
    if (!conveyor || conveyor.curve.length < 2) return;
    const at = (p: Position) => sceneAt(area, p);
    this.selectionLayer.add(
      new THREE.Mesh(tubeGeometry(conveyor, at, 0.15), this.highlightTubeMaterial),
    );
  }

  cutOff(limit: number | null, floors: FloorsShown | null = null): void {
    this.lowClip.constant = floors ? -floors.low : Infinity;
    if (floors) {
      for (const object of this.content.children) {
        const z: number = object.userData['z'];
        object.visible = object.userData['building'] ? floors.shows(z) : z < floors.low || floors.shows(z);
      }
      this.clip.constant = floors.high;
      return;
    }
    let roof = -Infinity;
    for (const object of this.content.children) {
      object.visible = limit === null || object.userData['z'] <= limit;
      if (object.visible && object.userData['building'])
        roof = Math.max(roof, object.userData['top']);
    }
    this.clip.constant = limit === null ? Infinity : roof;
  }

  paint(selectedId: string | null, chosen: ReadonlySet<string>, owned: ReadonlySet<string>): void {
    for (const object of this.content.children) {
      const building: AreaBuilding | undefined = object.userData['building'];
      if (!building || !(object instanceof THREE.Mesh)) continue;
      object.material =
        building.id === selectedId
          ? this.highlightMaterial
          : chosen.has(building.id)
            ? this.chosenMaterial
            : owned.has(building.id)
              ? this.ownedMaterial
              : object.userData['material'];
    }
  }

  hitBy(press: Pick<Press, 'hits'>): AreaHit | null {
    const shown = this.content.children.filter(
      (o) => o.visible && (o.userData['building'] || o.userData['conveyors']),
    );
    const hit = press
      .hits(shown)
      .find(
        (h) =>
          !h.object.userData['conveyors'] ||
          this.clips.every((plane) => plane.distanceToPoint(h.point) >= 0),
      );
    if (!hit) return null;
    return {
      building: hit.object.userData['building'] ?? null,
      conveyor: mergedPieceHit<MapConveyor>(hit, 'conveyors'),
      metresFromCamera: hit.distance,
    };
  }

  buildingBounds(): THREE.Box3 {
    const bounds = new THREE.Box3();
    for (const object of this.content.children)
      if (object.userData['building']) bounds.expandByObject(object);
    return bounds;
  }

  machinesOnScreen(stage: Pick<Stage, 'onScreen'>): (ScreenPoint & { id: string })[] {
    return this.content.children
      .filter((o) => {
        const building: AreaBuilding | undefined = o.userData['building'];
        return o.visible && choosableAsFactoryMachine(building);
      })
      .flatMap((o) => {
        if (!(o instanceof THREE.Mesh)) return [];
        const geometry = o.geometry;
        if (!geometry.boundingBox) geometry.computeBoundingBox();
        const at = stage.onScreen(geometry.boundingBox!.getCenter(new THREE.Vector3()));
        const building: AreaBuilding = o.userData['building'];
        return at ? [{ id: building.id, ...at }] : [];
      });
  }

  dispose(): void {
    [this.content, this.previewLayer, this.selectionLayer].forEach((layer) => emptyGroup(layer));
    this.markerGeometry.dispose();
    this.materials.forEach((material) => material.dispose());
    this.outlineMaterials.forEach((material) => material.dispose());
  }

  private clipToArea(area: Area, middle: { x: number; y: number }): void {
    if (area.z0 === undefined || area.z1 === undefined) {
      this.bounds.forEach((plane) => (plane.constant = Infinity));
      return;
    }
    const [west, floor, north] = toScene({ x: area.x0, y: area.y0, z: area.z0 }, middle);
    const [east, roof, south] = toScene({ x: area.x1, y: area.y1, z: area.z1 }, middle);
    [-west, east, -floor, roof, -north, south].forEach(
      (constant, i) => (this.bounds[i].constant = constant),
    );
  }

  private outlineMaterial(colour: string, faded: boolean): THREE.LineBasicMaterial {
    const key = `${colour}${faded ? ':faded' : ''}`;
    let material = this.outlineMaterials.get(key);
    if (!material) {
      material = new THREE.LineBasicMaterial({
        color: colour,
        transparent: faded,
        opacity: faded ? UnconnectedToFactoryOpacity : 1,
      });
      this.outlineMaterials.set(key, material);
    }
    return material;
  }

  private material(colour: string, clipped = false, faded = false): THREE.MeshLambertMaterial {
    const key = `${colour}${clipped ? ':clipped' : ''}${faded ? ':faded' : ''}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        side: THREE.DoubleSide,
        clippingPlanes: clipped ? this.clips : [],
      });
      if (faded)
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
