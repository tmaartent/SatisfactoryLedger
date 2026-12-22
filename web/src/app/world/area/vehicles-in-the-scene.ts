import { computed, effect, signal, Signal, untracked, WritableSignal } from '@angular/core';
import * as THREE from 'three';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { PathKey, PathLook, pathLooks, PathLooks } from '../vehicles/path-looks';
import { VehiclePathFacts, vehiclePathFacts } from '../vehicles/vehicle-path-facts';
import { VehicleShapes } from '../vehicles/vehicles-on-the-map';
import { vehicleChoice } from '../vehicles/vehicle-choice';
import { VehicleDetails } from '../vehicles/vehicle-details';
import { VehicleListing } from '../vehicles/vehicle-listing';
import { VehicleRoute } from '../vehicles/vehicle-route';
import { pickedColour } from '../route-colours';
import { disposeGeometry, Press, Stage } from '../stage/stage';
import { Area, curveInArea, middleOf } from './area-model';
import { LayerMaterials } from './layer-materials';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { curveInCentimetres } from './rails-in-area';
import { curvePoints, dashedRibbon, ribbon, routeRibbon } from './ribbon';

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
const PickedPathWidth = 4.5;
const PickedPathLift = 0.3;
const PickedPathRenderOrder = 10;
const IntersectionMarkLift = 0.12;
const IntersectionHatch = { dash: 0.6, gap: 0.9, colour: '#111111' };
const Dashes = { dash: 4, gap: 3 };
const PlainPathKeyText = 'Vehicle path';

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
  const pickedPath = computed(() => inView().find((path) => path.id === pickedId()));
  effect(() => drawing.highlight(pickedPath(), middleOf(view.area())));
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
      const path = pickedPath();
      return path ? vehiclePathFacts(path, looks()) : null;
    }),
    hitBy: (press) => {
      if (view.defining()) return null;
      drawing.group.updateMatrixWorld(true);
      const hit = press
        .hits(drawing.pressable())
        .find((hit) => view.clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
      const id = hit && mergedPieceHit<string>(hit, 'paths');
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

class PathDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicle-paths' });
  private readonly drawn = new THREE.Group();
  private readonly picked = new THREE.Group();
  private readonly materials: LayerMaterials;
  private faded = false;

  constructor(clips: THREE.Plane[]) {
    this.materials = new LayerMaterials(clips);
    this.group.add(this.drawn, this.picked);
  }

  highlight(path: MapVehiclePath | undefined, middle: { x: number; y: number }): void {
    empty(this.picked);
    if (!path) return;
    const mesh = new THREE.Mesh(
      ribbon(curvePoints(path.curve, middle), PickedPathWidth, PickedPathLift),
      this.materials.onTopIn(pickedColour),
    );
    Object.assign(mesh, {
      name: 'picked-vehicle-path',
      renderOrder: PickedPathRenderOrder,
      userData: { path: path.id },
    });
    this.picked.add(mesh);
  }

  place(
    paths: readonly MapVehiclePath[],
    looks: PathLooks,
    middle: { x: number; y: number },
    faded: boolean,
  ): void {
    empty(this.drawn);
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
    return this.drawn.children;
  }

  dispose(): void {
    empty(this.drawn);
    empty(this.picked);
    this.materials.dispose();
  }

  private add(
    name: string,
    ids: string[],
    colour: string,
    geometryOf: (id: string) => THREE.BufferGeometry,
  ): void {
    const pieces = ids.map(geometryOf);
    const mesh = mergedPieces(pieces, this.materials.shadedIn(colour, this.faded), { paths: ids });
    mesh.name = name;
    pieces.forEach((piece) => piece.dispose());
    this.drawn.add(mesh);
  }
}

function empty(group: THREE.Group): void {
  group.traverse(disposeGeometry);
  group.clear();
}

class RouteDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicle-route' });
  private readonly materials = new LayerMaterials([]);

  place(
    paths: readonly MapVehiclePath[],
    route: VehicleRoute | null,
    middle: { x: number; y: number },
  ): THREE.Box3 | null {
    empty(this.group);
    const onRoute = route ? paths.filter((path) => route.paths.has(path.id)) : [];
    if (!route || onRoute.length === 0) return null;
    const mesh = routeRibbon(
      onRoute.map((path) => curvePoints(path.curve, middle)),
      this.materials.onTopIn(route.colour),
    );
    Object.assign(mesh, {
      name: 'vehicle-route',
      userData: { vehicle: route.name, paths: onRoute.map((path) => path.id) },
    });
    this.group.add(mesh);
    this.group.updateMatrixWorld(true);
    return new THREE.Box3().setFromObject(this.group);
  }

  dispose(): void {
    empty(this.group);
    this.materials.dispose();
  }
}
