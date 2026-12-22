import { computed, effect, signal, Signal, untracked, WritableSignal } from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { PathKey, PathLook, pathLooks, PathLooks } from '../vehicles/path-looks';
import { VehiclePathFacts, vehiclePathFacts } from '../vehicles/vehicle-path-facts';
import { VehicleShapes } from '../vehicles/vehicles-on-the-map';
import { vehicleChoice } from '../vehicles/vehicle-choice';
import { VehicleDetails } from '../vehicles/vehicle-details';
import { VehicleListing } from '../vehicles/vehicle-listing';
import { VehicleRoute } from '../vehicles/vehicle-route';
import { disposeGeometry, Press, Stage } from '../stage/stage';
import { Area, curveInArea, middleOf, UnconnectedToFactoryOpacity } from './area-model';
import { pieceAt, pieceStarts } from './merged-pieces';
import { curveInCentimetres } from './rails-in-area';
import { curvePoints, dashedRibbon, ribbon } from './ribbon';

export interface VehiclePathHit {
  metresFromCamera: number;
  pick(): void;
}

export interface VehiclesInTheScene {
  readonly key: Signal<readonly PathKey[]>;
  readonly picked: Signal<VehiclePathFacts | null>;
  readonly offersTab: Signal<boolean>;
  readonly listing: Signal<VehicleListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly details: Signal<VehicleDetails | null>;
  hitBy(press: Pick<Press, 'hits'>): VehiclePathHit | null;
  letGo(): void;
  attach(stage: Pick<Stage, 'scene'>): void;
  dispose(): void;
}

export interface VehiclesView {
  snapshot: () => { id: string } | undefined;
  shapes: () => VehicleShapes | undefined;
  area: () => Area;
  factoryView: () => boolean;
  defining: () => boolean;
  clips: THREE.Plane[];
  itemName: (item: string) => string;
  frame: (box: THREE.Box3) => void;
  areaFramed: () => boolean;
}

const PathWidth = 3.5;
const PathLift = 0.08;
const IntersectionMarkLift = 0.12;
const IntersectionHatch = { dash: 0.6, gap: 0.9, colour: '#111111' };
const Dashes = { dash: 4, gap: 3 };
const PlainPathKeyText = 'Vehicle path';
const RouteWidth = 1.5;
const RouteLift = 1.2;
const RouteRenderOrder = 11;

export function vehiclesInTheScene(view: VehiclesView): VehiclesInTheScene {
  const paths = computed(() => view.shapes()?.vehiclePaths ?? []);
  const looks = computed(() => pathLooks(paths(), view.shapes()?.truckStations ?? []));
  const inView = computed(() => {
    const area = view.area();
    return paths().filter((path) => curveInArea(curveInCentimetres(path.curve), area));
  });
  const drawing = new PathDrawing(view.clips);
  const pickedId = signal<string | null>(null);
  effect(() => drawing.place(inView(), looks(), middleOf(view.area()), view.factoryView()));
  const drawnIds = computed(() => new Set(inView().map((path) => path.id)));
  const choice = vehicleChoice({
    snapshot: view.snapshot,
    stations: () => view.shapes()?.truckStations ?? [],
    itemName: view.itemName,
    listed: (vehicle) => vehicle.legs.some((leg) => leg.paths.some((path) => drawnIds().has(path))),
  });
  const routeDrawing = new RouteDrawing();
  let framed: string | null = null;
  effect(() => {
    const route = view.factoryView() ? null : choice.route();
    const bounds = routeDrawing.place(inView(), route, middleOf(view.area()));
    if (!view.areaFramed()) return;
    const id = bounds ? untracked(choice.chosen) : null;
    if (bounds && id !== framed) untracked(() => view.frame(bounds));
    framed = id;
  });

  return {
    key: computed(() =>
      pathLooks(inView()).keys.map((key) =>
        key.key === 'path' ? { ...key, text: PlainPathKeyText } : key,
      ),
    ),
    picked: computed(() => {
      const id = pickedId();
      const path = id === null ? undefined : inView().find((candidate) => candidate.id === id);
      return path ? vehiclePathFacts(path, looks()) : null;
    }),
    hitBy: (press) => {
      if (view.defining()) return null;
      drawing.group.updateMatrixWorld(true);
      const hit = press
        .hits(drawing.pressable())
        .find((hit) => view.clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
      const id = hit && pathHit(hit);
      return id ? { metresFromCamera: hit.distance, pick: () => pickedId.set(id) } : null;
    },
    offersTab: computed(() => !view.factoryView() && inView().length > 0),
    listing: choice.listing,
    chosen: choice.chosen,
    details: choice.details,
    letGo: () => pickedId.set(null),
    attach: (stage) => stage.scene.add(drawing.group, routeDrawing.group),
    dispose: () => {
      drawing.dispose();
      routeDrawing.dispose();
    },
  };
}

function pathHit(hit: THREE.Intersection): string | null {
  const paths: string[] | undefined = hit.object.userData['paths'];
  return paths && hit.faceIndex != null
    ? paths[pieceAt(hit.object.userData['starts'], hit.faceIndex)]
    : null;
}

class PathDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicle-paths' });
  private readonly materials = new Map<string, THREE.MeshLambertMaterial>();
  private faded = false;

  constructor(private readonly clips: THREE.Plane[]) {}

  place(
    paths: readonly MapVehiclePath[],
    looks: PathLooks,
    middle: { x: number; y: number },
    faded: boolean,
  ): void {
    this.clear();
    this.faded = faded;
    const points = new Map(paths.map((path) => [path.id, curvePoints(path.curve, middle)]));
    const byLook = new Map<string, { look: PathLook; ids: string[] }>();
    for (const path of paths) {
      const look = looks.of(path.id);
      const key = `${look.colour}:${look.dashes}`;
      const group = byLook.get(key) ?? { look, ids: [] };
      group.ids.push(path.id);
      byLook.set(key, group);
    }
    for (const { look, ids } of byLook.values())
      this.add('vehicle-paths', ids, look.colour, (id) =>
        look.dashes === null
          ? ribbon(points.get(id)!, PathWidth, PathLift)
          : dashedRibbon(points.get(id)!, PathWidth, PathLift, Dashes),
      );
    const intersections = paths.filter((path) => looks.of(path.id).hatched).map((path) => path.id);
    if (intersections.length > 0)
      this.add('intersections', intersections, IntersectionHatch.colour, (id) =>
        dashedRibbon(points.get(id)!, PathWidth, IntersectionMarkLift, IntersectionHatch),
      );
  }

  pressable(): THREE.Object3D[] {
    return this.group.children;
  }

  dispose(): void {
    this.clear();
    this.materials.forEach((material) => material.dispose());
  }

  private add(
    name: string,
    ids: string[],
    colour: string,
    geometryOf: (id: string) => THREE.BufferGeometry,
  ): void {
    const pieces = ids.map(geometryOf);
    const mesh = new THREE.Mesh(mergeGeometries(pieces), this.material(colour));
    mesh.name = name;
    mesh.userData = {
      paths: ids,
      starts: pieceStarts(pieces.map((piece) => piece.getAttribute('position').count / 3)),
    };
    pieces.forEach((piece) => piece.dispose());
    this.group.add(mesh);
  }

  private clear(): void {
    this.group.traverse(disposeGeometry);
    this.group.clear();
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

class RouteDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicle-route' });
  private readonly materials = new Map<string, THREE.MeshBasicMaterial>();

  place(
    paths: readonly MapVehiclePath[],
    route: VehicleRoute | null,
    middle: { x: number; y: number },
  ): THREE.Box3 | null {
    this.group.traverse(disposeGeometry);
    this.group.clear();
    const onRoute = route ? paths.filter((path) => route.paths.has(path.id)) : [];
    if (!route || onRoute.length === 0) return null;
    const mesh = new THREE.Mesh(
      mergeGeometries(
        onRoute.map((path) => ribbon(curvePoints(path.curve, middle), RouteWidth, RouteLift)),
      ),
      this.material(route.colour),
    );
    Object.assign(mesh, {
      name: 'vehicle-route',
      userData: { vehicle: route.name, paths: onRoute.map((path) => path.id) },
      renderOrder: RouteRenderOrder,
    });
    this.group.add(mesh);
    this.group.updateMatrixWorld(true);
    return new THREE.Box3().setFromObject(this.group);
  }

  dispose(): void {
    this.group.traverse(disposeGeometry);
    this.group.clear();
    this.materials.forEach((material) => material.dispose());
  }

  private material(colour: string): THREE.MeshBasicMaterial {
    let material = this.materials.get(colour);
    if (!material) {
      material = new THREE.MeshBasicMaterial({
        color: colour,
        side: THREE.DoubleSide,
        depthTest: false,
      });
      this.materials.set(colour, material);
    }
    return material;
  }
}
