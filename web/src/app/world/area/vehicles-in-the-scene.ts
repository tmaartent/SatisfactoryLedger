import { computed, effect, signal, Signal } from '@angular/core';
import * as THREE from 'three';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { TrackPosition } from '../../api/models/track-position';
import { ShownRisk } from '../risks/risk-details';
import {
  PathDesignChoice,
  pathDesignChoice,
  PathDesignTabKey,
} from '../vehicles/path-design-choice';
import { PathKey, PathLook, pathLooks, PathLooks } from '../vehicles/path-looks';
import { savedVehicleText } from '../vehicles/vehicle-listing';
import { vehiclePathFacts } from '../vehicles/vehicle-path-facts';
import { PressedPath } from '../vehicles/vehicle-path-info';
import {
  VehicleChoice,
  vehicleChoice,
  VehicleShapes,
  VehiclesTabKey,
} from '../vehicles/vehicle-choice';
import { VehicleRoute } from '../vehicles/vehicle-route';
import { pickedPathColour } from '../route-colours';
import { disposeGeometry } from '../stage/stage';
import { Area, curveInArea, inArea, inCentimetres, middleOf, toScene } from './area-model';
import { LayerMaterials } from './layer-materials';
import { LitInTheScene, NamedPieces, PressableLayer, SceneLayer } from './layers-in-the-scene';
import { litRibbon } from './lit-meshes';
import { litRiskInTheScene } from './lit-risk-in-the-scene';
import { mergedPieceHit, mergedPieces } from './merged-pieces';
import { curveInCentimetres } from './rails-in-area';
import { curvePoints, dashedRibbon, inLane, ribbon } from './ribbon';
import { DrawnRoute, RouteDrawing } from './route-drawing';
import { VehicleBoxes } from './vehicle-boxes';

export interface PressedVehiclePath {
  kind: 'vehicle path';
  path: PressedPath;
}

export interface VehiclesInTheScene {
  readonly key: Signal<readonly PathKey[]>;
  readonly offersTab: Signal<boolean>;
  readonly choice: VehicleChoice;
  readonly offersDesignTab: Signal<boolean>;
  readonly design: PathDesignChoice;
  readonly layer: PressableLayer<never, PressedVehiclePath>;
  readonly riskLayer: SceneLayer<ShownRisk>;
  select(vehicle: string): void;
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
  vehiclePressed: () => void;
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
  const placesInTheArea = computed(
    () =>
      new Map(
        view
          .shapes()
          ?.vehicles.filter(({ place }) => inTheArea(place))
          .map(({ id, place }) => [id, place]),
      ),
  );
  const choice = vehicleChoice({
    snapshot: view.snapshot,
    shapes: view.shapes,
    itemName: view.itemName,
    area: {
      lists: (vehicle) =>
        vehicle.legs.some((leg) => leg.paths.some((path) => drawnIds().has(path))) ||
        vehicle.risks.some(({ position }) => inTheArea(position)) ||
        placesInTheArea().has(vehicle.id),
      holds: inTheArea,
    },
  });
  const standing = computed(() => (view.factoryView() ? [] : choice.standing()));
  const boxes = new VehicleBoxes(view.clips);
  effect(() => boxes.place(standing(), middleOf(view.area())));
  effect(() => boxes.standOut(choice.details()?.id ?? null));
  const vehicleAt = ({ object }: THREE.Intersection) =>
    standing().find(({ id }) => id === object.userData['vehicle']);
  const select = (vehicle: string) => {
    choice.select(vehicle);
    view.vehiclePressed();
  };
  const riskOfTheVehicle = computed(() =>
    !view.factoryView() && view.openTab() === VehiclesTabKey ? choice.riskFacts() : null,
  );
  const routeDrawing = new RouteDrawing('vehicle-route');
  effect(() => {
    const chosen = view.factoryView() ? null : choice.route();
    const routes = riskOfTheVehicle()?.vehicles ?? (chosen ? [chosen] : []);
    routeDrawing.place(sideBySide(routes, inView(), middleOf(view.area())));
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
  const litRisk = litRiskInTheScene({
    risk: () => {
      const chosen = riskOfTheVehicle()?.risk;
      if (chosen)
        return {
          what: chosen,
          lines: [],
          position: inTheArea(chosen.position) ? chosen.position : null,
        };
      const what = designRisk();
      return (
        what && {
          what,
          lines: inView().filter((path) => what.paths.includes(path.id)),
          position: what.position,
        }
      );
    },
    area: view.area,
  });

  return {
    key: computed(() => pathLooks(inView()).keys),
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
    select,
    bounds: () => {
      const bounds = boundsOf(inView());
      if (view.factoryView()) return bounds;
      for (const place of placesInTheArea().values())
        bounds.expandByPoint(
          new THREE.Vector3(...toScene(inCentimetres(place), middleOf(view.area()))),
        );
      return bounds;
    },
    layer: {
      drawing: [drawing, routeDrawing, boxes],
      pieces: {
        names: computed((): readonly NamedPieces[] => [
          { inTheHint: ['vehicle path'], inTheInfo: 'a vehicle path', toSee: 'what it is' },
          ...(view.factoryView()
            ? []
            : [{ inTheHint: ['vehicle'], inTheInfo: 'a vehicle', toSee: 'its route' }]),
        ]),
        pressed: computed((): PressedVehiclePath | null => {
          const path = pickedPath();
          if (!path) return null;
          const facts = vehiclePathFacts(path);
          return {
            kind: 'vehicle path',
            path: view.factoryView()
              ? { facts }
              : { facts, vehicles: choice.vehiclesOver(path.id) },
          };
        }),
        pressable: () => [...drawing.pressable(), ...boxes.pressable()],
        pickAt: (hit) => {
          const vehicle = vehicleAt(hit);
          if (vehicle)
            return () => {
              pickedId.set(null);
              select(vehicle.id);
            };
          const id = mergedPieceHit<string>(hit, 'paths');
          return id ? () => pickedId.set(id) : null;
        },
        textAt: (hit) => {
          const vehicle = vehicleAt(hit);
          return vehicle ? savedVehicleText(vehicle) : null;
        },
        letGo: () => pickedId.set(null),
      },
      lit,
    },
    riskLayer: {
      ...litRisk,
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

function sideBySide(
  routes: readonly VehicleRoute[],
  paths: readonly MapVehiclePath[],
  middle: { x: number; y: number },
): DrawnRoute[] {
  return routes.map((route) => ({
    of: route.name,
    colour: route.colour,
    lines: paths
      .filter((path) => route.paths.has(path.id))
      .map((path) => {
        const sharing = routes.filter((one) => one.paths.has(path.id));
        const inItsLane = { lane: sharing.indexOf(route), of: sharing.length };
        return { id: path.id, points: inLane(curvePoints(path.curve, middle), inItsLane) };
      }),
  }));
}
