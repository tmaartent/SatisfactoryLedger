import { HttpErrorResponse } from '@angular/common/http';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { FitVisible } from '../rails/rails-on-the-map';
import { vehiclesOnTheMap } from './vehicles-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletZoomTimer(map);
    container.remove();
  }
});

function mapOnPage(): L.Map {
  const container = document.createElement('div');
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 0], 0);
  maps.push(map);
  return map;
}

const path = (
  id: string,
  from: number,
  to: number,
  marks: Partial<MapVehiclePath> = {},
): MapVehiclePath => ({
  id,
  type: 'universal',
  vehiclePathNetwork: 0,
  unused: false,
  legacy: false,
  intersection: false,
  verdicts: [
    { vehicle: 'truck', verdict: 'Valid', virtualLengthMetres: Math.abs(to - from) },
    { vehicle: 'tractor', verdict: 'TooSteep', virtualLengthMetres: Math.abs(to - from) + 0.25 },
  ],
  curve: [
    {
      location: { x: from, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
    {
      location: { x: to, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
  ],
  ...marks,
});

const aRoad = [
  path('there', 0, 50),
  path('back', 50, 0, { intersection: true }),
  path('old', 0, -40, { legacy: true }),
  path('half-built', 100, 140, { unused: true, vehiclePathNetwork: 1 }),
];

const station = (id: string, x: number, marks: Partial<MapTruckStation> = {}): MapTruckStation => ({
  id,
  name: id,
  place: { x, y: 0, z: 0 },
  unloads: false,
  fluid: false,
  vehiclePathNetwork: 0,
  unused: false,
  refuelling: 'noVehicleRefuels',
  fuelPerMinute: null,
  fuel: null,
  vehicles: [],
  ...marks,
});

const itsStations = [
  station('Ore in', 0, {
    refuelling: 'known',
    fuelPerMinute: 0.0451,
    fuel: 'Desc_Coal_C',
    vehicles: [
      { name: 'f1', type: 'truck' },
      { name: '', type: 'fluidTruck' },
    ],
  }),
  station('Water out', 50, { unloads: true, fluid: true }),
  station('', 200, { vehiclePathNetwork: 2, unused: true }),
];

const vehicle = (name: string, marks: Partial<VehicleResponse> = {}): VehicleResponse => ({
  id: `id of ${name}`,
  type: 'truck',
  name,
  error: null,
  fuel: 'Desc_Coal_C',
  stops: [],
  legs: [],
  routeLengthMetres: null,
  roundTripSeconds: null,
  refuelsAt: [],
  ...marks,
});

const aFleet: VehiclesResponse = {
  holdsVehiclePaths: true,
  vehicles: [
    vehicle(''),
    vehicle('f1'),
    vehicle('v1', { type: 'fluidTruck', error: 'Unable to reach station' }),
  ],
};

const neverAnswered = new Promise<VehiclesResponse>(() => undefined);

function onAMap(
  paths: MapVehiclePath[] = aRoad,
  stations: MapTruckStation[] = itsStations,
  vehicles: VehiclesResponse | Promise<VehiclesResponse> = neverAnswered,
  fitVisible: FitVisible = () => undefined,
) {
  const api = {
    invoke$Response: vi.fn(async (fn: unknown) => ({
      status: 200,
      body: fn === getVehicles ? await vehicles : undefined,
    })),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const shapes = signal({ vehiclePaths: paths, truckStations: stations });
  let infoShown = 0;
  const onTheMap = TestBed.runInInjectionContext(() =>
    vehiclesOnTheMap(
      () => ({ id: 's1' }),
      shapes,
      () => infoShown++,
      (item) => (item === 'Desc_Coal_C' ? 'Coal' : item),
      fitVisible,
    ),
  );
  const map = mapOnPage();
  onTheMap.attach(map);
  TestBed.tick();
  const element = map.getContainer();
  const drawn = (selector: string) =>
    element.querySelectorAll(`.leaflet-vehicle-paths-pane ${selector}`);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  return { onTheMap, map, element, drawn, shapes, settled, infoShown: () => infoShown };
}

const click = (element: Element) =>
  element.dispatchEvent(new MouseEvent('click', { bubbles: true }));

describe('vehiclesOnTheMap: the vehicle path layer of the map', () => {
  it('draws every vehicle path of the snapshot in its own pane', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path')).toHaveLength(4);
  });

  it('draws a path in the neutral colour, a legacy path purple and dashed, an unused one muted and dashed', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path.path')[0].getAttribute('stroke')).toBe('#d7ccc8');
    expect(drawn('path.vehicle-path.legacy')[0].getAttribute('stroke-dasharray')).toBe('6 4');
    expect(drawn('path.vehicle-path.unused')[0].getAttribute('stroke-dasharray')).toBe('4 4');
  });

  it('hatches the paths in an intersection', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path.intersection')).toHaveLength(1);
    expect(drawn('path.intersection-hatching')).toHaveLength(1);
  });

  it('marks which way each path runs once zoomed in', () => {
    const { map, drawn } = onAMap();
    expect(drawn('.vehicle-path-way')).toHaveLength(0);

    map.setZoom(1, { animate: false });

    expect(drawn('.vehicle-path-way')).toHaveLength(4);
  });

  it('holds paths only when the snapshot has some, and draws none for a snapshot without them', () => {
    const { onTheMap, drawn } = onAMap([], []);

    expect(onTheMap.holdsPaths()).toBe(false);
    expect(drawn('path')).toHaveLength(0);
  });

  it('hides the layer when switched off and draws it again when switched on', () => {
    const { onTheMap, drawn } = onAMap();

    onTheMap.shown.set(false);
    TestBed.tick();
    expect(drawn('path.vehicle-path')).toHaveLength(0);

    onTheMap.shown.set(true);
    TestBed.tick();
    expect(drawn('path.vehicle-path')).toHaveLength(4);
  });

  it('shows a clicked path in the Info panel with its type, network, legacy mark and the games verdicts', () => {
    const { onTheMap, drawn, infoShown } = onAMap();

    click(drawn('path.vehicle-path.legacy')[0]);
    TestBed.tick();

    expect(infoShown()).toBe(1);
    expect(onTheMap.picked()).toEqual({
      id: 'old',
      type: 'Universal vehicle path',
      network: 'Vehicle path network 1 of 3',
      legacy: true,
      verdicts: [
        { vehicle: 'Truck', verdict: 'can drive it', virtualLength: '40.00 m' },
        { vehicle: 'Tractor', verdict: 'too steep', virtualLength: '40.25 m' },
      ],
    });
    expect(drawn('path.picked-vehicle-path')).toHaveLength(1);
  });

  it('lets go of the clicked path on a click elsewhere on the map', () => {
    const { onTheMap, map, drawn } = onAMap();
    click(drawn('path.vehicle-path.path')[0]);
    TestBed.tick();

    map.fire('click', { latlng: L.latLng(500, 500) });
    TestBed.tick();

    expect(onTheMap.picked()).toBeNull();
    expect(drawn('path.picked-vehicle-path')).toHaveLength(0);
  });

  it('lets go of the clicked path when asked', () => {
    const { onTheMap, drawn } = onAMap();
    click(drawn('path.vehicle-path.path')[0]);
    TestBed.tick();

    onTheMap.letGo();

    expect(onTheMap.picked()).toBeNull();
  });

  it('marks each truck station L when it loads and U when it unloads, solid and fluid by colour', () => {
    const { drawn } = onAMap();

    const markers = [...drawn('.truck-station')];
    expect(markers.map((marker) => marker.textContent)).toEqual(['L', 'U', 'L']);
    expect(drawn('.truck-station.solid')).toHaveLength(2);
    expect(drawn('.truck-station.fluid')).toHaveLength(1);
    expect(drawn('.truck-station.fluid')[0].getAttribute('style')).toContain('#4fc3f7');
    expect(drawn('.truck-station.solid')[0].getAttribute('style')).toContain('#8d6e63');
  });

  it('marks a truck station where a vehicle refuels with the fuel mark', () => {
    const { drawn, onTheMap } = onAMap();

    expect([...drawn('.truck-station.refuels')].map((marker) => marker.textContent)).toEqual(['L']);
    expect(onTheMap.looks().stationKeys.map((key) => key.text)).toContain(
      'Fuel mark: a vehicle refuels here',
    );
  });

  it('shows a clicked truck station with the fuel it hands out a minute and the vehicles that stop there', () => {
    const { onTheMap, drawn } = onAMap();

    click(drawn('.truck-station.refuels')[0]);
    TestBed.tick();

    expect(onTheMap.pickedStation()).toEqual(
      expect.objectContaining({
        fuel: 'Hands out 0.0451 Coal a minute',
        vehicles: ['f1', 'Fluid truck'],
      }),
    );
  });

  it('says so when what a truck station hands out is not known', () => {
    const { onTheMap, drawn } = onAMap(aRoad, [station('Busy', 0, { refuelling: 'notKnown' })]);

    click(drawn('.truck-station')[0]);
    TestBed.tick();

    expect(drawn('.truck-station.refuels')).toHaveLength(0);
    expect(onTheMap.pickedStation()?.fuel).toBe(
      "What it hands out isn't known: a vehicle that stops here hasn't docked there often enough yet",
    );
  });

  it('hides the truck stations with the vehicle path layer', () => {
    const { onTheMap, drawn } = onAMap();

    onTheMap.shown.set(false);
    TestBed.tick();

    expect(drawn('.truck-station')).toHaveLength(0);
  });

  it('holds the layer for a snapshot whose truck stations join no path', () => {
    const { onTheMap, drawn } = onAMap([], itsStations);

    expect(onTheMap.holdsPaths()).toBe(true);
    expect(drawn('.truck-station')).toHaveLength(3);
  });

  it('shows a clicked truck station in the Info panel with its name, load or unload, form and network', () => {
    const { onTheMap, drawn, infoShown } = onAMap();

    click(drawn('.truck-station.fluid')[0]);
    TestBed.tick();

    expect(infoShown()).toBe(1);
    expect(onTheMap.picked()).toBeNull();
    expect(onTheMap.pickedStation()).toEqual({
      id: 'Water out',
      name: 'Water out',
      does: 'Unloads',
      form: 'Fluid',
      network: 'Vehicle path network 1 of 3',
      fuel: 'No vehicle refuels here',
      vehicles: [],
    });
    expect(drawn('.truck-station.picked')).toHaveLength(1);
  });

  it('names a truck station never renamed in the game after its kind', () => {
    const { onTheMap, drawn } = onAMap();

    click(drawn('.truck-station')[2]);
    TestBed.tick();

    expect(onTheMap.pickedStation()).toEqual(
      expect.objectContaining({
        name: 'Truck station',
        network: 'Vehicle path network 3 of 3, unused: no vehicle stops on it',
      }),
    );
  });

  it('lets go of the clicked truck station when a path is clicked, and when asked', () => {
    const { onTheMap, drawn } = onAMap();
    click(drawn('.truck-station')[0]);
    TestBed.tick();

    click(drawn('path.vehicle-path.path')[0]);
    TestBed.tick();
    expect(onTheMap.pickedStation()).toBeNull();
    expect(onTheMap.picked()?.id).toBe('there');

    click(drawn('.truck-station')[0]);
    TestBed.tick();
    onTheMap.letGo();
    expect(onTheMap.pickedStation()).toBeNull();
  });
});

describe('vehiclesOnTheMap: the Vehicles tab', () => {
  it('lists each vehicle with its swatch, kind, name and the games error in its wording', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, aFleet);
    await settled();

    expect(onTheMap.listing()).toEqual({
      state: 'ready',
      vehicles: [
        { id: 'id of ', colour: '#26c6da', kind: 'Truck', name: 'Unnamed', error: null },
        { id: 'id of f1', colour: '#ffca28', kind: 'Truck', name: 'f1', error: null },
        {
          id: 'id of v1',
          colour: '#9ccc65',
          kind: 'Fluid truck',
          name: 'v1',
          error: 'Unable to reach station',
        },
      ],
    });
  });

  it('says the vehicles are being worked out while the analysis service works on them', () => {
    const { onTheMap } = onAMap();

    expect(onTheMap.listing()).toEqual({ state: 'pending' });
  });

  it('says why when the vehicles could not be worked out', async () => {
    const failed = Promise.reject(
      new HttpErrorResponse({ status: 500, error: { detail: 'A path looped into itself' } }),
    );
    failed.catch(() => undefined);
    const { onTheMap, settled } = onAMap(aRoad, itsStations, failed);
    await settled();

    expect(onTheMap.listing()).toEqual({ state: 'failed', reason: 'A path looped into itself' });
  });

  it('says the vehicles were not read for a snapshot without vehicle paths', async () => {
    const { onTheMap, settled } = onAMap([], [], { holdsVehiclePaths: false, vehicles: [] });
    await settled();

    expect(onTheMap.listing()).toEqual({ state: 'notRead' });
  });

  it('offers the tab for a snapshot with vehicle paths, or one whose vehicles were not read or failed, and not for a world without roads', async () => {
    const withPaths = onAMap(aRoad, itsStations, aFleet);
    await withPaths.settled();
    expect(withPaths.onTheMap.offersTab()).toBe(true);
    TestBed.resetTestingModule();

    const notRead = onAMap([], [], { holdsVehiclePaths: false, vehicles: [] });
    await notRead.settled();
    expect(notRead.onTheMap.offersTab()).toBe(true);
    TestBed.resetTestingModule();

    const withoutRoads = onAMap([], [], { holdsVehiclePaths: true, vehicles: [] });
    await withoutRoads.settled();
    expect(withoutRoads.onTheMap.offersTab()).toBe(false);
  });

  it('says no vehicle drives by itself when the snapshot holds paths but no such vehicle', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, {
      holdsVehiclePaths: true,
      vehicles: [],
    });
    await settled();

    expect(onTheMap.listing()).toEqual({ state: 'ready', vehicles: [] });
  });
});

const stop = (station: string | null) => ({ node: `node of ${station}`, station });

const aRun = vehicle('f1', {
  stops: [stop('Ore in'), stop('Water out')],
  legs: [
    { paths: ['there'], lengthMetres: 50, problem: null },
    { paths: ['back'], lengthMetres: 50.25, problem: null },
  ],
  routeLengthMetres: 100.25,
  roundTripSeconds: 41.72425,
  refuelsAt: ['Ore in'],
});

const aBrokenRun = vehicle('v1', {
  type: 'fluidTruck',
  error: 'Unable to reach station',
  stops: [stop('Ore in'), stop('Water out'), stop(null)],
  legs: [
    { paths: ['there'], lengthMetres: 50, problem: null },
    { paths: [], lengthMetres: null, problem: 'tie' },
    { paths: [], lengthMetres: null, problem: 'noWay' },
  ],
});

const runs: VehiclesResponse = { holdsVehiclePaths: true, vehicles: [aRun, aBrokenRun] };

describe('vehiclesOnTheMap: choosing a vehicle', () => {
  it('outlines the chosen vehicles route in its colour and fades the other paths', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.chosen.set('id of f1');
    TestBed.tick();

    const outlines = [...drawn('path.route-outline')];
    expect(outlines.map((outline) => outline.getAttribute('stroke'))).toEqual([
      '#26c6da',
      '#26c6da',
    ]);
    expect(drawn('path.vehicle-path.off-route')).toHaveLength(2);
    expect(drawn('path.vehicle-path:not(.off-route)')).toHaveLength(2);
  });

  it('numbers the chosen vehicles stops at their truck stations', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.chosen.set('id of f1');
    TestBed.tick();

    expect([...drawn('.route-stop')].map((stop) => stop.getAttribute('title'))).toEqual([
      'Stop 1: Ore in',
      'Stop 2: Water out',
    ]);
  });

  it('frames the chosen vehicles route', async () => {
    const fitVisible = vi.fn<FitVisible>();
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs, fitVisible);
    await settled();

    onTheMap.chosen.set('id of f1');
    TestBed.tick();

    expect(fitVisible).toHaveBeenCalledOnce();
    const [bounds] = fitVisible.mock.calls[0];
    expect([bounds.getWest(), bounds.getEast()]).toEqual([0, 50]);
  });

  it('draws no outline for a leg without a predicted way', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.chosen.set('id of v1');
    TestBed.tick();

    expect(drawn('path.route-outline')).toHaveLength(1);
    expect(drawn('path.vehicle-path:not(.off-route)')).toHaveLength(1);
  });

  it('lets go of the chosen vehicle: the map returns to the plain layout', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();
    onTheMap.chosen.set('id of f1');
    TestBed.tick();

    onTheMap.chosen.set(null);
    TestBed.tick();

    expect(drawn('path.route-outline')).toHaveLength(0);
    expect(drawn('.route-stop')).toHaveLength(0);
    expect(drawn('path.vehicle-path.off-route')).toHaveLength(0);
  });

  it('shows the chosen vehicles kind, error, stops in order, route length, round trip, fuel and where it refuels', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.chosen.set('id of f1');
    TestBed.tick();

    expect(onTheMap.details()).toEqual({
      id: 'id of f1',
      name: 'f1',
      kind: 'Truck',
      error: null,
      stops: ['Ore in', 'Water out'],
      unpredictable: [],
      routeLength: '100.3 m',
      roundTrip: '41.7 s',
      fuel: 'Coal',
      refuelsAt: ['Ore in, which hands out 0.0451 Coal a minute'],
    });
  });

  it('says why a leg has no predicted way, and that the route length is then not known', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.chosen.set('id of v1');
    TestBed.tick();

    expect(onTheMap.details()).toEqual(
      expect.objectContaining({
        kind: 'Fluid truck',
        error: 'Unable to reach station',
        stops: ['Ore in', 'Water out', 'a path node without a truck station'],
        unpredictable: [
          'Water out → a path node without a truck station: two ways of equal length, so not predicted',
          'a path node without a truck station → Ore in: no way there',
        ],
        routeLength: 'not known: a leg has no predicted way',
        roundTrip: 'not known: no truck station on its route has timed two of its docks',
        refuelsAt: [],
      }),
    );
  });
});
