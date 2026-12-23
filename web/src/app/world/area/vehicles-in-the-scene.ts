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
import { pickedPathColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { Area, curveInArea, middleOf } from './area-model';
import { LayerMaterials } from './layer-materials';
import { LitInTheScene, SceneLayer } from './layers-in-the-scene';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { curveInCentimetres } from './rails-in-area';
import { curvePoints, dashedRibbon, ribbon, routeRibbon } from './ribbon';

export interface VehiclesInTheScene {
  readonly key: Signal<readonly PathKey[]>;
  readonly picked: Signal<VehiclePathFacts | null>;
  readonly offersTab: Signal<boolean>;
  readonly listing: Signal<VehicleListing>;
  readonly chosen: WritableSignal<string | null>;
  readonly details: Signal<VehicleDetails | null>;
  readonly layer: SceneLayer;
  bounds(): THREE.Box3;
}

export interface VehiclesView {
  snapshot: () => { id: string } | undefined;
  shapes: () => VehicleShapes | undefined;
  area: () => Area;
  factoryView: () => boolean;
  clips: THREE.Plane[];
  itemName: (item: string) => string;
}

const PathWidth = 3.5;
const PathLift = 0.08;
const PickedPathWidth = 4.5;
const PickedPathLift = 0.3;
const PickedPathRenderOrder = 10;
const Dashes = { dash: 4, gap: 3 };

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
  const lit = signal<LitInTheScene | null>(null);
  effect(() => {
    const route = view.factoryView() ? null : choice.route();
    const bounds = routeDrawing.place(inView(), route, middleOf(view.area()));
    const what = untracked(choice.chosen);
    lit.set(bounds && what ? { what, bounds, pointerOver: [] } : null);
  });

  return {
    key: computed(() => pathLooks(inView()).keys),
    picked: computed(() => {
      const path = pickedPath();
      return path ? vehiclePathFacts(path) : null;
    }),
    offersTab: computed(() => !view.factoryView() && inView().length > 0),
    listing: choice.listing,
    chosen: choice.chosen,
    details: choice.details,
    bounds: () => {
      const middle = middleOf(view.area());
      return new THREE.Box3().setFromPoints(
        inView().flatMap((path) => curvePoints(path.curve, middle)),
      );
    },
    layer: {
      drawing: [drawing, routeDrawing],
      pieces: {
        pressable: () => drawing.pressable(),
        pickAt: (hit) => {
          const id = mergedPieceHit<string>(hit, 'paths');
          return id ? () => pickedId.set(id) : null;
        },
        letGo: () => pickedId.set(null),
      },
      lit,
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
      this.materials.onTopIn(pickedPathColour),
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
      this.add(ids, look.colour, (id) =>
        look.dashes === null
          ? ribbon(points.get(id)!, PathWidth, PathLift)
          : dashedRibbon(points.get(id)!, PathWidth, PathLift, Dashes),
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
    ids: string[],
    colour: string,
    geometryOf: (id: string) => THREE.BufferGeometry,
  ): void {
    const pieces = ids.map(geometryOf);
    const mesh = mergedPieces(pieces, this.materials.shadedIn(colour, this.faded), { paths: ids });
    mesh.name = 'vehicle-paths';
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
