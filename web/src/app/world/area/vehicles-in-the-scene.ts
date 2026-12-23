import { computed, effect, signal, Signal } from '@angular/core';
import * as THREE from 'three';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { TrackPosition } from '../../api/models/track-position';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { ShownRisk } from '../risks/risk-details';
import {
  PathDesignChoice,
  pathDesignChoice,
  PathDesignTabKey,
} from '../vehicles/path-design-choice';
import { PathKey, PathLook, pathLooks, PathLooks } from '../vehicles/path-looks';
import { VehiclePathFacts, vehiclePathFacts } from '../vehicles/vehicle-path-facts';
import { VehicleShapes } from '../vehicles/vehicles-on-the-map';
import { VehicleChoice, vehicleChoice, VehiclesTabKey } from '../vehicles/vehicle-choice';
import { VehicleRoute } from '../vehicles/vehicle-route';
import { pickedColour, pickedPathColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { Area, curveInArea, inArea, inCentimetres, middleOf, toScene } from './area-model';
import { LayerMaterials } from './layer-materials';
import { LitInTheScene, SceneLayer } from './layers-in-the-scene';
import { litRibbon, litRing } from './lit-meshes';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { curveInCentimetres } from './rails-in-area';
import { curvePoints, dashedRibbon, inLane, ribbon, routeRibbon } from './ribbon';

export interface VehiclesInTheScene {
  readonly key: Signal<readonly PathKey[]>;
  readonly picked: Signal<VehiclePathFacts | null>;
  readonly offersTab: Signal<boolean>;
  readonly choice: VehicleChoice;
  readonly offersDesignTab: Signal<boolean>;
  readonly design: PathDesignChoice;
  readonly layer: SceneLayer;
  readonly riskLayer: SceneLayer<ShownRisk>;
  bounds(): THREE.Box3;
}

export interface VehiclesView {
  snapshot: () => { id: string } | undefined;
  shapes: () => VehicleShapes | undefined;
  area: () => Area;
  factoryView: () => boolean;
  openTab: () => string | undefined;
  clips: THREE.Plane[];
  itemName: (item: string) => string;
}

const PathWidth = 3.5;
const PathLift = 0.08;
const Dashes = { dash: 4, gap: 3 };

export function vehiclesInTheScene(view: VehiclesView): VehiclesInTheScene {
  const paths = computed(() => view.shapes()?.vehiclePaths ?? []);
  const looks = computed(() => pathLooks(paths(), view.shapes()?.truckStations ?? []));
  const inView = computed(() => {
    const area = view.area();
    return paths().filter((path) => curveInArea(curveInCentimetres(path.curve), area));
  });
  const inTheArea = (position: TrackPosition | null) =>
    position !== null && inArea(inCentimetres(position), view.area());
  const boundsOf = (paths: readonly MapVehiclePath[]) => {
    const middle = middleOf(view.area());
    return new THREE.Box3().setFromPoints(paths.flatMap((path) => curvePoints(path.curve, middle)));
  };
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
    listed: (vehicle) =>
      vehicle.legs.some((leg) => leg.paths.some((path) => drawnIds().has(path))) ||
      vehicle.risks.some(({ position }) => inTheArea(position)),
  });
  const riskOfTheVehicle = computed(() =>
    !view.factoryView() && view.openTab() === VehiclesTabKey ? choice.riskFacts() : null,
  );
  const routeDrawing = new RouteDrawing();
  effect(() => {
    const chosen = view.factoryView() ? null : choice.route();
    const routes = riskOfTheVehicle()?.vehicles ?? (chosen ? [chosen] : []);
    routeDrawing.place(inView(), routes, middleOf(view.area()));
  });
  const lit = computed((): LitInTheScene | null => {
    const [what, route] = [choice.chosen(), choice.route()];
    if (view.factoryView() || !what || !route) return null;
    const onRoute = inView().filter((path) => route.paths.has(path.id));
    return onRoute.length > 0 ? { what, bounds: boundsOf(onRoute), pointerOver: [] } : null;
  });
  const design = pathDesignChoice({
    snapshot: view.snapshot,
    listed: ({ position }) => inTheArea(position),
  });
  const designRisk = computed(() =>
    !view.factoryView() && view.openTab() === PathDesignTabKey ? design.picked() : null,
  );
  const placeInTheArea = ({ position }: VehicleRiskResponse): RiskPlace | null =>
    inTheArea(position) ? { paths: [], position } : null;
  const riskDrawing = new RiskDrawing();
  const litRisk = signal<LitInTheScene | null>(null);
  effect(() => {
    const chosen = riskOfTheVehicle()?.risk;
    const place = chosen ? placeInTheArea(chosen) : designRisk();
    const drawn = riskDrawing.place(inView(), place, middleOf(view.area()));
    const what = chosen ?? place;
    litRisk.set(what && drawn && { what, ...drawn });
  });

  return {
    key: computed(() => pathLooks(inView()).keys),
    picked: computed(() => {
      const path = pickedPath();
      return path ? vehiclePathFacts(path) : null;
    }),
    offersTab: computed(() => {
      const listing = choice.listing();
      const listsVehicles = listing.state === 'ready' && listing.vehicles.length > 0;
      return !view.factoryView() && (inView().length > 0 || listsVehicles);
    }),
    offersDesignTab: computed(() => {
      const stations = view.shapes()?.truckStations ?? [];
      return (
        !view.factoryView() &&
        (inView().length > 0 || stations.some((station) => inTheArea(station.place)))
      );
    }),
    design,
    choice,
    bounds: () => boundsOf(inView()),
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
    riskLayer: {
      drawing: [riskDrawing],
      lit: litRisk,
      card: computed(() => riskOfTheVehicle() ?? design.details()),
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
    const mesh = litRibbon(
      [curvePoints(path.curve, middle)],
      this.materials.onTopIn(pickedPathColour),
    );
    Object.assign(mesh, { name: 'picked-vehicle-path', userData: { path: path.id } });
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
    routes: readonly VehicleRoute[],
    middle: { x: number; y: number },
  ): void {
    empty(this.group);
    for (const route of routes) {
      const onRoute = paths.filter((path) => route.paths.has(path.id));
      if (onRoute.length === 0) continue;
      const lines = onRoute.map((path) => {
        const sharing = routes.filter((one) => one.paths.has(path.id));
        const inItsLane = { lane: sharing.indexOf(route), of: sharing.length };
        return inLane(curvePoints(path.curve, middle), inItsLane);
      });
      const userData = { vehicle: route.name, paths: onRoute.map((path) => path.id) };
      const mesh = routeRibbon(lines, this.materials.onTopIn(route.colour));
      this.group.add(Object.assign(mesh, { name: 'vehicle-route', userData }));
    }
  }

  dispose(): void {
    empty(this.group);
    this.materials.dispose();
  }
}

interface RiskPlace {
  readonly paths: readonly string[];
  readonly position: TrackPosition | null;
}

class RiskDrawing {
  readonly group = Object.assign(new THREE.Group(), { name: 'vehicle-risk' });
  private readonly materials = new LayerMaterials([]);

  place(
    paths: readonly MapVehiclePath[],
    risk: RiskPlace | null,
    middle: { x: number; y: number },
  ): Pick<LitInTheScene, 'bounds' | 'pointerOver'> | null {
    empty(this.group);
    if (!risk) return null;
    const yellow = this.materials.onTopIn(pickedColour);
    const concerned = paths.filter((path) => risk.paths.includes(path.id));
    if (concerned.length > 0) {
      const mesh = litRibbon(
        concerned.map((path) => curvePoints(path.curve, middle)),
        yellow,
      );
      const userData = { paths: concerned.map((path) => path.id) };
      this.group.add(Object.assign(mesh, { name: 'picked-risk', userData }));
    }
    if (risk.position) {
      const at = new THREE.Vector3(...toScene(inCentimetres(risk.position), middle));
      this.group.add(Object.assign(litRing(at, yellow), { name: 'picked-risk-place' }));
    }
    if (this.group.children.length === 0) return null;
    this.group.updateMatrixWorld(true);
    return {
      bounds: new THREE.Box3().setFromObject(this.group),
      pointerOver: [...this.group.children],
    };
  }

  dispose(): void {
    empty(this.group);
    this.materials.dispose();
  }
}
