import { HttpErrorResponse } from '@angular/common/http';
import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getVehiclePathDesignRisks } from '../../api/fn/world/get-vehicle-path-design-risks';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehicle } from '../../api/models/map-vehicle';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { VehicleLegResponse } from '../../api/models/vehicle-leg-response';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { MapView } from '../map/map-view';
import { VehicleShapes } from './vehicle-choice';
import { Fleet, Vehicle } from './fleet';
import { answered } from './fleet.testing';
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
  const map = L.map(container, { crs: L.CRS.Simple, minZoom: -3 }).setView([0, 0], 0);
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
  condition: 'connected',
  verdicts: [
    {
      vehicle: 'truck',
      vehicleTypeName: 'Truck',
      verdict: 'Valid',
      virtualLengthMetres: Math.abs(to - from),
    },
    {
      vehicle: 'tractor',
      vehicleTypeName: 'Tractor',
      verdict: 'TooSteep',
      virtualLengthMetres: Math.abs(to - from) + 0.25,
    },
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
  path('back', 50, 0, { condition: 'intersecting' }),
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
  cargo: [],
  fuelInSlot: null,
  holds: null,
  vehicles: [],
  ...marks,
});

const itsStations = [
  station('Ore in', 0, {
    refuelling: 'known',
    fuelPerMinute: 0.0451,
    fuel: 'Desc_Coal_C',
    cargo: ['Desc_Coal_C'],
    fuelInSlot: ['Desc_Coal_C'],
    holds: { Desc_Coal_C: 200 },
    vehicles: [
      { name: 'f1', type: 'truck', typeName: 'Truck' },
      { name: '', type: 'fluidTruck', typeName: 'Fluid truck' },
    ],
  }),
  station('Water out', 50, { unloads: true, fluid: true, fuelInSlot: [], holds: {} }),
  station('', 200, { vehiclePathNetwork: 2, unused: true }),
];

const vehicle = (name: string, marks: Partial<Vehicle> = {}): Vehicle => ({
  id: `id of ${name}`,
  type: 'truck',
  typeName: 'Truck',
  name,
  error: null,
  fuel: 'Desc_Coal_C',
  stops: [],
  legs: [],
  routeLengthMetres: null,
  roundTripSeconds: null,
  refuelsAt: [],
  risks: [],
  ...marks,
});

const NotChecked =
  "The snapshot doesn't hold the vehicle paths: import the save again to check this.";

const noVehicleRisks = {
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
};

const aFleet: Fleet = {
  ...noVehicleRisks,
  holdsVehiclePaths: true,
  vehicles: [
    vehicle(''),
    vehicle('f1'),
    vehicle('v1', {
      type: 'fluidTruck',
      typeName: 'Fluid truck',
      error: 'Unable to reach station',
    }),
  ],
};

const vehiclesNotRead: Fleet = {
  holdsVehiclePaths: false,
  vehicles: [],
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: NotChecked,
  flowAnalysisPending: false,
};

const neverAnswered = new Promise<Fleet>(() => undefined);

const noDesignRisks: VehiclePathDesignRisksResponse = {
  risks: [],
  kinds: [],
  notCheckedBecause: null,
};

function onAMap(
  paths: MapVehiclePath[] = aRoad,
  stations: MapTruckStation[] = itsStations,
  vehicles: Fleet | Promise<Fleet> | (() => Promise<Fleet>) = neverAnswered,
  highlighted: MapView['highlight'] = () => undefined,
  designRisks: VehiclePathDesignRisksResponse = noDesignRisks,
  savedPlaces: Pick<VehicleShapes, 'vehicles' | 'holdsSavedPlaces'> = {
    vehicles: [],
    holdsSavedPlaces: true,
  },
) {
  const answers = new Map<unknown, unknown>([
    [
      getVehicles,
      async () => answered(await (typeof vehicles === 'function' ? vehicles() : vehicles)),
    ],
    [getVehiclePathDesignRisks, designRisks],
  ]);
  const api = {
    invoke$Response: vi.fn(async (fn: unknown) => {
      const answer = answers.get(fn);
      return { status: 200, body: await (typeof answer === 'function' ? answer() : answer) };
    }),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const shapes = signal({ vehiclePaths: paths, truckStations: stations, ...savedPlaces });
  const openTab = signal('path-design');
  const choosingAnArea = signal(false);
  const stationFindings = signal<TruckStationFinding[] | undefined>(undefined);
  const onTheMap = TestBed.runInInjectionContext(() =>
    vehiclesOnTheMap(
      () => ({ id: 's1' }),
      shapes,
      openTab,
      (item) => (item === 'Desc_Coal_C' ? 'Coal' : item),
      stationFindings,
      { highlight: highlighted },
      () => openTab.set('vehicles'),
      choosingAnArea,
    ),
  );
  const map = mapOnPage();
  onTheMap.attach(map);
  TestBed.tick();
  const element = map.getContainer();
  const drawn = (selector: string) =>
    element.querySelectorAll(`.leaflet-vehicle-paths-pane ${selector}`);
  const settled = () => TestBed.inject(ApplicationRef).whenStable();
  return {
    onTheMap,
    map,
    element,
    drawn,
    shapes,
    openTab,
    choosingAnArea,
    stationFindings,
    settled,
  };
}

const press = (element: Element) =>
  element.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true }));

const click = (element: Element) => {
  press(element);
  element.dispatchEvent(new MouseEvent('click', { bubbles: true }));
};

const tooltipOver = (map: L.Map, drawn: Element): string[] => {
  drawn.dispatchEvent(new MouseEvent('mouseover', { bubbles: true }));
  const tooltips = [...map.getContainer().querySelectorAll('.leaflet-tooltip')];
  return tooltips.at(-1)?.innerHTML.split('<br>') ?? [];
};

describe('vehiclesOnTheMap: the vehicle path layer of the map', () => {
  it('draws every vehicle path of the snapshot in its own pane', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path')).toHaveLength(4);
  });

  it('draws a path in the colour of its condition, a legacy path and an unused one dashed', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path.connected')[0].getAttribute('stroke')).toBe('#2f9bff');
    expect(drawn('path.vehicle-path.intersecting')[0].getAttribute('stroke')).toBe('#4cd964');
    expect(drawn('path.vehicle-path.legacy')[0].getAttribute('stroke-dasharray')).toBe('6 4');
    expect(drawn('path.vehicle-path.unused')[0].getAttribute('stroke-dasharray')).toBe('4 4');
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

  it('tells a paths type, legacy mark, the vehicles that can drive it and its length in its tooltip', () => {
    const { map, drawn } = onAMap();

    expect(tooltipOver(map, drawn('path.vehicle-path.legacy')[0])).toEqual([
      '<b>Universal vehicle path</b>',
      "Legacy path: made from a route recorded before 1.2, so it can't be edited",
      'Vehicles that can drive it: Truck',
      'Average length: 40.0 m',
    ]);
  });

  it('says so in its tooltip when no vehicle stops on a paths network', () => {
    const { map, drawn } = onAMap();

    expect(tooltipOver(map, drawn('path.vehicle-path.unused')[0])).toContain(
      'No vehicle stops anywhere on this path or the paths connected to it',
    );
  });

  it('averages a paths length over the vehicles that can drive it', () => {
    const { map, drawn } = onAMap([
      path('main', 0, 50, {
        verdicts: [
          { vehicle: 'truck', vehicleTypeName: 'Truck', verdict: 'Valid', virtualLengthMetres: 40 },
          {
            vehicle: 'explorer',
            vehicleTypeName: 'Explorer',
            verdict: 'Valid',
            virtualLengthMetres: 43,
          },
          {
            vehicle: 'tractor',
            vehicleTypeName: 'Tractor',
            verdict: 'TooSteep',
            virtualLengthMetres: 90,
          },
        ],
      }),
    ]);

    const tooltip = tooltipOver(map, drawn('path.vehicle-path')[0]);

    expect(tooltip).toContain('Vehicles that can drive it: Truck, Explorer');
    expect(tooltip).toContain('Average length: 41.5 m');
  });

  it('says so when no vehicle can drive a path, with its length averaged over all of them', () => {
    const { map, drawn } = onAMap([
      path('steep', 0, 50, {
        verdicts: [
          {
            vehicle: 'truck',
            vehicleTypeName: 'Truck',
            verdict: 'TooSteep',
            virtualLengthMetres: 40,
          },
          {
            vehicle: 'tractor',
            vehicleTypeName: 'Tractor',
            verdict: 'TooSteep',
            virtualLengthMetres: 42,
          },
        ],
      }),
    ]);

    const tooltip = tooltipOver(map, drawn('path.vehicle-path')[0]);

    expect(tooltip).toContain('No vehicle can drive it');
    expect(tooltip).toContain('Average length: 41.0 m');
  });

  it('says in the tooltip of a path without verdicts that the game has not judged it', () => {
    const { map, drawn } = onAMap([path('new', 0, 50, { verdicts: [] })]);

    expect(tooltipOver(map, drawn('path.vehicle-path')[0])).toContain(
      'The game has neither judged nor measured this path',
    );
  });

  it('highlights a clicked path beneath the paths, its tooltip making way for the popup', () => {
    const { map, drawn } = onAMap();
    const legacy = drawn('path.vehicle-path.legacy')[0];
    tooltipOver(map, legacy);

    click(legacy);

    const highlight = drawn('path.picked-vehicle-path');
    expect(highlight).toHaveLength(1);
    expect(highlight[0].getAttribute('stroke')).toBe('#ffffff');
    expect(highlight[0].getAttribute('d')).toBe(legacy.getAttribute('d'));
    expect(highlight[0].previousElementSibling).toBeNull();
    expect(map.getContainer().querySelectorAll('.leaflet-tooltip')).toHaveLength(0);
  });

  it('highlights a path tapped beside its thin line', () => {
    const { drawn } = onAMap();
    const line = drawn('path.vehicle-path')[2].getAttribute('d');

    click(drawn('path.vehicle-path-touch')[2]);

    expect(drawn('path.picked-vehicle-path')[0].getAttribute('d')).toBe(line);
  });

  it('highlights the path pressed, also when the browser puts the click beside it', () => {
    const { map, drawn } = onAMap();
    const line = drawn('path.vehicle-path')[2].getAttribute('d');

    press(drawn('path.vehicle-path-touch')[2]);
    map.getContainer().dispatchEvent(new MouseEvent('click', { bubbles: true }));

    expect(drawn('path.picked-vehicle-path')[0]?.getAttribute('d')).toBe(line);
  });

  it('draws the touch targets beneath every line, so that a tap on a line is for that line', () => {
    const { drawn } = onAMap();

    const targets = [...drawn('path.vehicle-path-touch')];
    const firstLine = drawn('path.vehicle-path-casing')[0];

    expect(targets).toHaveLength(4);
    expect(
      targets.every(
        (target) => target.compareDocumentPosition(firstLine) & Node.DOCUMENT_POSITION_FOLLOWING,
      ),
    ).toBe(true);
  });

  it('keeps a clicked path highlighted when the layer is drawn again', () => {
    const { onTheMap, drawn } = onAMap();
    click(drawn('path.vehicle-path.legacy')[0]);

    onTheMap.shown.set(false);
    TestBed.tick();
    expect(drawn('path.picked-vehicle-path')).toHaveLength(0);

    onTheMap.shown.set(true);
    TestBed.tick();
    expect(drawn('path.picked-vehicle-path')).toHaveLength(1);
  });

  it('lets go of the clicked path on a click elsewhere on the map', () => {
    const { map, drawn } = onAMap();
    click(drawn('path.vehicle-path.connected')[0]);

    click(map.getContainer());

    expect(drawn('path.picked-vehicle-path')).toHaveLength(0);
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

  it('tells a truck stations load or unload, form, cargo, fuel slot, fuel a minute and vehicles in its tooltip', () => {
    const { map, drawn } = onAMap();

    expect(tooltipOver(map, drawn('.truck-station.refuels')[0])).toEqual([
      '<b>Ore in</b>',
      'Loads Coal · Solid',
      'Held at the save: Coal × 200',
      'Fuel in its slot: Coal',
      'Hands out 0.0451 Coal a minute',
      'Vehicles that stop here: f1, Fluid truck',
    ]);
    expect(tooltipOver(map, drawn('.truck-station.fluid')[0])).toEqual([
      '<b>Water out</b>',
      'Unloads · Fluid · no cargo seen in the save',
      'Held at the save (m³): empty',
      'No fuel in its slot',
      'No vehicle refuels here',
      'No vehicle that drives by itself stops here',
    ]);
  });

  it('tells in a truck stations tooltip what its vehicles burn in the model, once the analysis is worked out', () => {
    const { map, drawn, stationFindings } = onAMap();

    stationFindings.set([
      {
        id: 'Ore in',
        className: 'Build_TruckStation_C',
        fuel: 'Desc_Coal_C',
        approximate: false,
        burns: 0.0451,
        supplied: 0.04,
        noVehicleRefuels: false,
        position: null,
      },
    ]);
    TestBed.tick();

    const tooltip = tooltipOver(map, drawn('.truck-station.refuels')[0]);
    expect(tooltip).toContain('Vehicles burn Coal 0.0451/min · gets 0.04');
    expect(tooltip).not.toContain('Hands out 0.0451 Coal a minute');
  });

  it("keeps a truck station's open tooltip open, once, with what the analysis says when it arrives", () => {
    const { map, drawn, stationFindings } = onAMap();
    tooltipOver(map, drawn('.truck-station.refuels')[0]);

    stationFindings.set([
      {
        id: 'Ore in',
        className: 'Build_TruckStation_C',
        fuel: 'Desc_Coal_C',
        approximate: false,
        burns: 0.0451,
        supplied: 0.04,
        noVehicleRefuels: false,
        position: null,
      },
    ]);
    TestBed.tick();

    const open = [...map.getContainer().querySelectorAll('.leaflet-tooltip')];
    expect(open).toHaveLength(1);
    expect(open[0].innerHTML).toContain('Vehicles burn Coal 0.0451/min · gets 0.04');
  });

  it('names the fuel in a truck stations slot when how much it hands out is not known', () => {
    const { map, drawn } = onAMap(aRoad, [
      station('Busy', 0, { refuelling: 'notKnown', fuelInSlot: ['Desc_Coal_C'] }),
    ]);

    expect(drawn('.truck-station.refuels')).toHaveLength(0);
    const tooltip = tooltipOver(map, drawn('.truck-station')[0]);
    expect(tooltip).toContain('Fuel in its slot: Coal');
    expect(tooltip).toContain(
      "How much fuel it hands out isn't known: a vehicle that stops here hasn't docked there often enough yet",
    );
  });

  it('draws the truck stations only once zoomed in far enough to tell them apart', () => {
    const { map, drawn } = onAMap();

    map.setZoom(-1, { animate: false });
    expect(drawn('.truck-station')).toHaveLength(0);
    expect(drawn('path.vehicle-path')).toHaveLength(4);

    map.setZoom(0, { animate: false });
    expect(drawn('.truck-station')).toHaveLength(3);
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

  it('names a truck station never renamed in the game after its kind', () => {
    const { map, drawn } = onAMap();

    const tooltip = tooltipOver(map, drawn('.truck-station')[2]);

    expect(tooltip[0]).toBe('<b>Truck station</b>');
    expect(drawn('.truck-station')[2].getAttribute('aria-label')).toBe('Truck station');
  });

  it('highlights a clicked truck station until a path is clicked, also after zooming out and in', () => {
    const { map, drawn } = onAMap();
    click(drawn('.truck-station.fluid')[0]);
    expect(drawn('.truck-station.fluid.picked')).toHaveLength(1);

    map.setZoom(-2, { animate: false });
    map.setZoom(0, { animate: false });
    expect(drawn('.truck-station.fluid.picked')).toHaveLength(1);

    click(drawn('path.vehicle-path.connected')[0]);
    expect(drawn('.truck-station.picked')).toHaveLength(0);
    expect(drawn('path.picked-vehicle-path')).toHaveLength(1);
  });

  it('highlights no clicked truck station while an area is being chosen', () => {
    const { drawn, choosingAnArea } = onAMap();
    choosingAnArea.set(true);

    click(drawn('.truck-station.fluid')[0]);

    expect(drawn('.truck-station.picked')).toHaveLength(0);
  });
});

const stood = (name: string, x: number, y = 0, yaw = 0): MapVehicle => ({
  id: `id of ${name}`,
  type: 'truck',
  place: { x, y, z: 0 },
  yaw,
});

async function aFleetOnTheMap(
  vehicles: MapVehicle[] = [stood('', 20), stood('f1', 100, 40, 90), stood('v1', 140)],
  fleet: Fleet | (() => Promise<Fleet>) = aFleet,
) {
  const page = onAMap(aRoad, itsStations, fleet, undefined, undefined, {
    vehicles,
    holdsSavedPlaces: true,
  });
  await page.settled();
  const marker = (name: string) => page.drawn(`.vehicle-marker[aria-label="${name}"]`)[0];
  return { ...page, marker };
}

describe('vehiclesOnTheMap: the vehicles at their saved place', () => {
  it('draws every vehicle that drives by itself at its saved place', async () => {
    const { drawn, marker } = await aFleetOnTheMap();

    expect(drawn('.vehicle-marker')).toHaveLength(3);
    const placed = marker('f1').parentElement?.style;
    expect([placed?.left, placed?.top]).toEqual(['100px', '40px']);
  });

  it('gives each vehicle its colour of the list', async () => {
    const { marker, onTheMap } = await aFleetOnTheMap();

    const listing = onTheMap.choice.listing();
    const listed = listing.state === 'ready' ? listing.vehicles : [];
    expect(listed).toHaveLength(3);
    for (const { name, colour } of listed)
      expect(marker(name).getAttribute('style')).toContain(`--vehicle: ${colour}`);
  });

  it('points a vehicle the way it faced, clockwise from east', async () => {
    const { marker } = await aFleetOnTheMap();

    expect(marker('f1').querySelector('svg')?.style.transform).toBe('rotate(90deg)');
    expect(marker('v1').querySelector('svg')?.style.transform).toBe('rotate(0deg)');
  });

  it('puts a red mark on a vehicle with a saved vehicle error only', async () => {
    const { drawn, marker } = await aFleetOnTheMap();

    expect(drawn('.vehicle-marker.with-error')).toHaveLength(1);
    expect(marker('v1').classList).toContain('with-error');
  });

  it('tells a vehicles name, type and error in its tooltip, and that it stood here when the game was saved', async () => {
    const { map, marker } = await aFleetOnTheMap();

    expect(tooltipOver(map, marker('v1'))).toEqual([
      '<b>v1</b>',
      'Fluid truck',
      'Unable to reach station',
      'Stood here when the game was saved',
    ]);
    expect(tooltipOver(map, marker('f1'))).toEqual([
      '<b>f1</b>',
      'Truck',
      'Stood here when the game was saved',
    ]);
  });

  it('draws the vehicles at every zoom level, smaller when zoomed out', async () => {
    const { map, drawn } = await aFleetOnTheMap();
    const sizes = [-3, -1, 1].map((zoom) => {
      map.setZoom(zoom, { animate: false });
      expect(drawn('.vehicle-marker')).toHaveLength(3);
      return map.getPane('vehicles')?.style.getPropertyValue('--vehicle-size');
    });

    expect(sizes).toEqual(['12px', '14px', '24px']);
  });

  const oneAtAStation = [stood('', 25), stood('f1', 49, 0.8), stood('v1', 69)];

  it('moves a vehicle at a truck station aside of its mark, and leaves one waiting for it at its own place', async () => {
    const { drawn, marker } = await aFleetOnTheMap(oneAtAStation);

    expect(drawn('.vehicle-marker.aside')).toHaveLength(1);
    expect(marker('f1').classList).toContain('aside');
  });

  it('leaves a vehicle at a truck station at its saved place where the stations are not drawn', async () => {
    const { map, drawn, marker } = await aFleetOnTheMap(oneAtAStation);

    map.setZoom(-1, { animate: false });
    expect(drawn('.truck-station')).toHaveLength(0);
    expect(drawn('.vehicle-marker.aside')).toHaveLength(0);

    map.setZoom(0, { animate: false });
    expect(drawn('.truck-station')).toHaveLength(3);
    expect(marker('f1').classList).toContain('aside');
  });

  it('offers to hide the vehicles of a snapshot without vehicle paths or truck stations', async () => {
    const page = onAMap([], [], aFleet, undefined, undefined, {
      vehicles: [stood('f1', 100)],
      holdsSavedPlaces: true,
    });
    await page.settled();
    expect(page.drawn('.vehicle-marker')).toHaveLength(1);
    expect(page.onTheMap.offersToggle()).toBe(true);

    page.onTheMap.shown.set(false);
    TestBed.tick();
    expect(page.drawn('.vehicle-marker')).toHaveLength(0);
    expect(page.onTheMap.offersToggle()).toBe(true);
  });

  it('offers nothing to hide in a world without roads or vehicles', async () => {
    const { onTheMap, settled } = onAMap([], [], { ...aFleet, vehicles: [] });
    await settled();

    expect(onTheMap.offersToggle()).toBe(false);
  });

  it('hides and shows the vehicles with the vehicle paths', async () => {
    const { onTheMap, drawn } = await aFleetOnTheMap();

    onTheMap.shown.set(false);
    TestBed.tick();
    expect(drawn('.vehicle-marker')).toHaveLength(0);

    onTheMap.shown.set(true);
    TestBed.tick();
    expect(drawn('.vehicle-marker')).toHaveLength(3);
  });

  it('draws no vehicle while the vehicles are worked out, nor when that failed', async () => {
    const places = { vehicles: [stood('f1', 100)], holdsSavedPlaces: true };
    const pending = onAMap(aRoad, itsStations, neverAnswered, undefined, undefined, places);

    expect(pending.drawn('path.vehicle-path')).toHaveLength(4);
    expect(pending.drawn('.vehicle-marker')).toHaveLength(0);

    TestBed.resetTestingModule();
    const failed = await aFleetOnTheMap(undefined, () =>
      Promise.reject(new HttpErrorResponse({ status: 500 })),
    );

    expect(failed.onTheMap.choice.listing().state).toBe('failed');
    expect(failed.drawn('.vehicle-marker')).toHaveLength(0);
  });

  it('keeps a vehicles tooltip open when the same vehicles are answered again', async () => {
    const { map, shapes, marker } = await aFleetOnTheMap();
    tooltipOver(map, marker('f1'));

    shapes.update((same) => ({ ...same, vehicles: [...same.vehicles] }));
    TestBed.tick();

    expect(map.getContainer().querySelectorAll('.leaflet-tooltip')).toHaveLength(1);
  });
});

describe('vehiclesOnTheMap: selecting a vehicle on the map', () => {
  it('selects a clicked vehicle in the list and has the page open the Vehicles tab', async () => {
    const { marker, onTheMap, openTab } = await aFleetOnTheMap();
    expect(openTab()).toBe('path-design');

    click(marker('f1'));

    expect(onTheMap.choice.asksToShowTheRow()).toBe(true);
    expect(onTheMap.choice.chosen()).toBe('id of f1');
    expect(openTab()).toBe('vehicles');
  });

  it('does nothing for a clicked vehicle while an area is being chosen', async () => {
    const { marker, onTheMap, openTab, choosingAnArea } = await aFleetOnTheMap();
    choosingAnArea.set(true);

    click(marker('f1'));

    expect(onTheMap.choice.chosen()).toBeNull();
    expect(openTab()).toBe('path-design');
  });

  it('keeps a vehicle selected that is clicked twice', async () => {
    const { marker, onTheMap } = await aFleetOnTheMap();

    click(marker('f1'));
    TestBed.tick();
    click(marker('f1'));
    TestBed.tick();

    expect(onTheMap.choice.chosen()).toBe('id of f1');
  });

  it('lets a vehicle selected in the list stand out, fades the others, and undoes both when it is let go', async () => {
    const { drawn, marker, onTheMap } = await aFleetOnTheMap();

    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();
    expect(drawn('.vehicle-marker.chosen')).toHaveLength(1);
    expect(marker('f1').classList).toContain('chosen');
    expect(drawn('.vehicle-marker.faded')).toHaveLength(2);

    onTheMap.choice.chosen.set(null);
    TestBed.tick();
    expect(drawn('.vehicle-marker.chosen, .vehicle-marker.faded')).toHaveLength(0);
  });

  it('goes to a faded vehicle that is clicked', async () => {
    const { marker, onTheMap } = await aFleetOnTheMap();
    click(marker('f1'));
    TestBed.tick();

    click(marker('v1'));
    TestBed.tick();

    expect(onTheMap.choice.chosen()).toBe('id of v1');
    expect(marker('v1').classList).toContain('chosen');
    expect(marker('f1').classList).toContain('faded');
  });

  it('still lets the selected vehicle stand out after hiding and showing the vehicle paths', async () => {
    const { drawn, marker, onTheMap } = await aFleetOnTheMap();
    click(marker('f1'));
    TestBed.tick();

    onTheMap.shown.set(false);
    TestBed.tick();
    onTheMap.shown.set(true);
    TestBed.tick();

    expect(marker('f1').classList).toContain('chosen');
    expect(drawn('.vehicle-marker.faded')).toHaveLength(2);
  });

  it('keeps the tooltip of a clicked vehicle open', async () => {
    const { map, marker } = await aFleetOnTheMap();
    tooltipOver(map, marker('f1'));

    click(marker('f1'));
    TestBed.tick();

    expect(map.getContainer().querySelectorAll('.leaflet-tooltip')).toHaveLength(1);
  });

  it('closes the tooltip of a tapped vehicle on a touch screen, where no mouse leaves it', async () => {
    vi.stubGlobal(
      'matchMedia',
      vi.fn((query: string) => ({ matches: query === '(hover: none)' })),
    );
    onTestFinished(() => void vi.unstubAllGlobals());
    const { map, marker } = await aFleetOnTheMap();

    click(marker('f1'));
    TestBed.tick();

    expect(map.getContainer().querySelectorAll('.leaflet-tooltip')).toHaveLength(0);
  });

  it('says in the details of a selected vehicle that its marker shows where it stood at the save', async () => {
    const { onTheMap, marker } = await aFleetOnTheMap();

    click(marker('f1'));
    TestBed.tick();

    expect(onTheMap.choice.details()?.savedPlace).toBe(
      'Its marker shows where it stood when the game was saved',
    );
  });
});

describe('vehiclesOnTheMap: the Vehicles tab', () => {
  it('lists each vehicle with its swatch, kind, name and the games error in its wording', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, aFleet);
    await settled();

    expect(onTheMap.choice.listing()).toEqual({
      state: 'ready',
      riskKinds: [],
      vehicles: [
        {
          id: 'id of v1',
          colour: '#9ccc65',
          kind: 'Fluid truck',
          name: 'v1',
          error: 'Unable to reach station',
          riskCount: 0,
        },
        { id: 'id of f1', colour: '#ffca28', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
        {
          id: 'id of ',
          colour: '#26c6da',
          kind: 'Truck',
          name: 'Unnamed',
          error: null,
          riskCount: 0,
        },
      ],
    });
  });

  it('says the vehicles are being worked out while the analysis service works on them', () => {
    const { onTheMap } = onAMap();

    expect(onTheMap.choice.listing()).toEqual({ state: 'pending' });
  });

  it('says why when the vehicles could not be worked out', async () => {
    const failed = Promise.reject(
      new HttpErrorResponse({ status: 500, error: { detail: 'A path looped into itself' } }),
    );
    failed.catch(() => undefined);
    const { onTheMap, settled } = onAMap(aRoad, itsStations, failed);
    await settled();

    expect(onTheMap.choice.listing()).toEqual({
      state: 'failed',
      reason: 'A path looped into itself',
    });
  });

  it('says the vehicles were not read for a snapshot without vehicle paths', async () => {
    const { onTheMap, settled } = onAMap([], [], vehiclesNotRead);
    await settled();

    expect(onTheMap.choice.listing()).toEqual({ state: 'notRead', risksNotChecked: NotChecked });
  });

  it('offers the tab for a snapshot with vehicle paths, or one whose vehicles were not read or failed, and not for a world without roads', async () => {
    const withPaths = onAMap(aRoad, itsStations, aFleet);
    await withPaths.settled();
    expect(withPaths.onTheMap.offersTab()).toBe(true);
    TestBed.resetTestingModule();

    const notRead = onAMap([], [], vehiclesNotRead);
    await notRead.settled();
    expect(notRead.onTheMap.offersTab()).toBe(true);
    TestBed.resetTestingModule();

    const withoutRoads = onAMap([], [], {
      ...noVehicleRisks,
      holdsVehiclePaths: true,
      vehicles: [],
    });
    await withoutRoads.settled();
    expect(withoutRoads.onTheMap.offersTab()).toBe(false);
  });

  it('is offered for vehicles in a world without roads, where the Path design tab is not', async () => {
    const { onTheMap, settled } = onAMap([], [], aFleet);
    await settled();

    expect(onTheMap.offersTab()).toBe(true);
    expect(onTheMap.offersDesignTab()).toBe(false);
  });

  it('says no vehicle drives by itself when the snapshot holds paths but no such vehicle', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, {
      ...noVehicleRisks,
      holdsVehiclePaths: true,
      vehicles: [],
    });
    await settled();

    expect(onTheMap.choice.listing()).toEqual({
      state: 'ready',
      vehicles: [],
      riskKinds: [],
    });
  });
});

const stop = (station: string | null) => ({
  node: `node of ${station}`,
  station,
  name: station,
  fluid: station === null ? null : station.startsWith('Water'),
});

const leg = (
  from: string | null,
  to: string | null,
  driven: Pick<VehicleLegResponse, 'paths' | 'lengthMetres' | 'problem' | 'problemText'>,
): VehicleLegResponse => ({ from: stop(from), to: stop(to), ...driven });

const aRun = vehicle('f1', {
  stops: [stop('Ore in'), stop('Water out')],
  legs: [
    leg('Ore in', 'Water out', {
      paths: ['there'],
      lengthMetres: 50,
      problem: null,
      problemText: null,
    }),
    leg('Water out', 'Ore in', {
      paths: ['back'],
      lengthMetres: 50.25,
      problem: null,
      problemText: null,
    }),
  ],
  routeLengthMetres: 100.25,
  roundTripSeconds: 41.72425,
  refuelsAt: [stop('Ore in')],
});

const aBrokenRun = vehicle('v1', {
  type: 'fluidTruck',
  typeName: 'Fluid truck',
  error: 'Unable to reach station',
  stops: [stop('Ore in'), stop('Water out'), stop(null)],
  legs: [
    leg('Ore in', 'Water out', {
      paths: ['there'],
      lengthMetres: 50,
      problem: null,
      problemText: null,
    }),
    leg('Water out', null, {
      paths: [],
      lengthMetres: null,
      problem: 'tie',
      problemText: 'two routes of equal length, so not predicted',
    }),
    leg(null, 'Ore in', {
      paths: [],
      lengthMetres: null,
      problem: 'noWay',
      problemText: 'no path',
    }),
  ],
});

const runs: Fleet = {
  ...noVehicleRisks,
  holdsVehiclePaths: true,
  vehicles: [aRun, aBrokenRun],
};

describe('vehiclesOnTheMap: the vehicles of a clicked path', () => {
  function clickingPaths(fleet: Fleet | Promise<Fleet> | (() => Promise<Fleet>) = runs) {
    const page = onAMap(aRoad, itsStations, fleet);
    const clickPath = (marks: string) => {
      click(page.drawn(`path.vehicle-path${marks}`)[0]);
      TestBed.tick();
    };
    const popup = () => page.element.querySelector('.leaflet-popup-content');
    const names = () => [...(popup()?.querySelectorAll('button') ?? [])];
    return { ...page, clickPath, popup, names };
  }

  async function clickedPath(marks: string, fleet: Fleet | (() => Promise<Fleet>) = runs) {
    const page = clickingPaths(fleet);
    await page.settled();
    page.clickPath(marks);
    return page;
  }

  it('lists every vehicle whose route drives over it, with its name, type and colour', async () => {
    const { names } = await clickedPath('.connected');

    expect(
      names().map((button) => [
        button.querySelector('.name')?.textContent,
        button.querySelector('.kind')?.textContent,
        button.querySelector<HTMLElement>('.swatch')?.style.getPropertyValue('--vehicle'),
      ]),
    ).toEqual([
      ['f1', 'Truck', '#26c6da'],
      ['v1', 'Fluid truck', expect.stringMatching(/^#/)],
    ]);
  });

  it('tells the facts of the paths tooltip above the vehicles', async () => {
    const { popup } = await clickedPath('.legacy');

    expect(popup()?.textContent).toContain('Universal vehicle path');
    expect(popup()?.textContent).toContain('Average length: 40.0 m');
  });

  it('says so when no vehicles route drives over the path', async () => {
    const { popup, names } = await clickedPath('.legacy');

    expect(popup()?.textContent).toContain("No vehicle's route drives here");
    expect(names()).toEqual([]);
  });

  it("doesn't claim that no route drives there while the vehicles are pending, and lists them once known", async () => {
    let answer: (fleet: Fleet) => void = () => undefined;
    const { clickPath, popup, names, settled } = clickingPaths(
      new Promise((resolve) => (answer = resolve)),
    );

    clickPath('.connected');
    expect(popup()?.textContent).toContain("Which vehicles drive here isn't known");
    expect(popup()?.textContent).not.toContain("No vehicle's route drives here");

    answer(runs);
    await settled();
    expect(names()).toHaveLength(2);
  });

  it("doesn't claim that no route drives there when asking for the vehicles failed", async () => {
    const { popup } = await clickedPath('.legacy', async () => {
      throw new HttpErrorResponse({ status: 500 });
    });

    expect(popup()?.textContent).toContain("Which vehicles drive here isn't known");
    expect(popup()?.textContent).not.toContain("No vehicle's route drives here");
  });

  it('selects no vehicle and opens no tab for a clicked path', async () => {
    const { onTheMap, openTab } = await clickedPath('.connected');

    expect(onTheMap.choice.chosen()).toBeNull();
    expect(openTab()).toBe('path-design');
  });

  it('selects the vehicle whose name is clicked in the Vehicles tab, and closes the popup over its route', async () => {
    const { onTheMap, openTab, names, popup } = await clickedPath('.connected');

    names()[1].click();
    TestBed.tick();

    expect(onTheMap.choice.chosen()).toBe('id of v1');
    expect(onTheMap.choice.asksToShowTheRow()).toBe(true);
    expect(openTab()).toBe('vehicles');
    expect(popup()).toBeNull();
  });

  it('opens for no path while an area is being chosen, nor outlines it', async () => {
    const { clickPath, choosingAnArea, drawn, popup, settled } = clickingPaths();
    await settled();
    choosingAnArea.set(true);

    clickPath('.connected');

    expect(popup()).toBeNull();
    expect(drawn('path.picked-vehicle-path')).toHaveLength(0);
  });

  it('selects no vehicle by its name while an area is being chosen', async () => {
    const { onTheMap, openTab, choosingAnArea, names } = await clickedPath('.connected');
    choosingAnArea.set(true);

    names()[0].click();
    TestBed.tick();

    expect(onTheMap.choice.chosen()).toBeNull();
    expect(openTab()).toBe('path-design');
    expect(names()).toHaveLength(2);
  });

  it('goes to the path clicked next', async () => {
    const { clickPath, element, names } = await clickedPath('.connected');

    clickPath('.intersecting');

    expect(element.querySelectorAll('.leaflet-popup')).toHaveLength(1);
    expect(names().map((button) => button.querySelector('.name')?.textContent)).toEqual(['f1']);
  });

  it('stays open when the same place on the path is clicked again', async () => {
    const { clickPath, drawn, popup } = await clickedPath('.connected');

    click(drawn('path.vehicle-path.connected')[0]);
    clickPath('.connected');

    expect(popup()).not.toBeNull();
  });

  it('opens again on a path whose popup was closed', async () => {
    const { clickPath, map, popup } = await clickedPath('.connected');

    map.closePopup();
    TestBed.tick();
    expect(popup()).toBeNull();

    clickPath('.connected');
    expect(popup()).not.toBeNull();
  });

  it('closes when a truck station is clicked', async () => {
    const { drawn, popup } = await clickedPath('.connected');

    click(drawn('.truck-station')[0]);
    TestBed.tick();

    expect(popup()).toBeNull();
  });

  it('closes when the vehicle paths are hidden', async () => {
    const { onTheMap, popup } = await clickedPath('.connected');

    onTheMap.shown.set(false);
    TestBed.tick();
    expect(popup()).toBeNull();
  });

  it('stays open when the map is drawn again', async () => {
    const { onTheMap, names } = await clickedPath('.connected');

    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    expect(names()).toHaveLength(2);
  });
});

describe('vehiclesOnTheMap: choosing a vehicle', () => {
  it('outlines the chosen vehicles route in its colour and fades the other paths', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.choice.chosen.set('id of f1');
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

    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    expect([...drawn('.route-stop')].map((stop) => stop.getAttribute('title'))).toEqual([
      'Stop 1: Ore in',
      'Stop 2: Water out',
    ]);
  });

  it('keeps the numbered stops when zoomed out past the truck stations', async () => {
    const { onTheMap, map, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();
    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    map.setZoom(-2, { animate: false });

    expect(drawn('.truck-station')).toHaveLength(0);
    expect(drawn('.route-stop')).toHaveLength(2);
  });

  it('highlights a clicked path on the route over the route outline', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();
    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    click(drawn('path.vehicle-path:not(.off-route)')[0]);

    const order = [...drawn('path')].map((line) => line.getAttribute('class')?.split(' ')[0]);
    expect(order.slice(0, 3)).toEqual(['route-outline', 'route-outline', 'picked-vehicle-path']);
  });

  it('draws the route outline beneath every path, also when the map is drawn again', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();
    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    const isOutline = [...drawn('path')].map((line) => line.classList.contains('route-outline'));
    expect(isOutline).toContain(true);
    expect(isOutline.indexOf(false)).toBe(drawn('path.route-outline').length);
  });

  it('frames the chosen vehicles route', async () => {
    const highlighted = vi.fn<MapView['highlight']>();
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs, highlighted);
    await settled();

    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    expect(highlighted).toHaveBeenCalledOnce();
    const [{ bounds }] = highlighted.mock.calls[0];
    expect([bounds.getWest(), bounds.getEast()]).toEqual([0, 50]);
  });

  it('frames the route of the selected vehicle again when its marker or its name on a path is clicked', async () => {
    const highlighted = vi.fn<MapView['highlight']>();
    const { onTheMap, drawn, element, settled } = onAMap(
      aRoad,
      itsStations,
      runs,
      highlighted,
      undefined,
      { vehicles: [stood('f1', 100)], holdsSavedPlaces: true },
    );
    await settled();
    const clicks = [
      () => click(drawn('.vehicle-marker')[0]),
      () => click(drawn('.vehicle-marker')[0]),
      () => {
        click(drawn('path.vehicle-path.connected')[0]);
        TestBed.tick();
        element.querySelector<HTMLButtonElement>('.leaflet-popup-content button')?.click();
      },
    ];

    const framed = clicks.map((clickIt) => {
      highlighted.mockClear();
      clickIt();
      TestBed.tick();
      return highlighted.mock.calls.map(([{ bounds }]) => [bounds.getWest(), bounds.getEast()]);
    });

    expect(framed).toEqual([[[0, 50]], [[0, 50]], [[0, 50]]]);
    expect(onTheMap.choice.chosen()).toBe('id of f1');
  });

  it('leaves the map where it is when a path is clicked while a vehicle is selected', async () => {
    const highlighted = vi.fn<MapView['highlight']>();
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs, highlighted);
    await settled();
    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();
    highlighted.mockClear();

    click(drawn('path.vehicle-path.connected')[0]);
    TestBed.tick();

    expect(drawn('path.picked-vehicle-path')).toHaveLength(1);
    expect(highlighted).not.toHaveBeenCalled();
  });

  it('draws no outline for a leg without a predicted way', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.choice.chosen.set('id of v1');
    TestBed.tick();

    expect(drawn('path.route-outline')).toHaveLength(1);
    expect(drawn('path.vehicle-path:not(.off-route)')).toHaveLength(1);
  });

  it('lets go of the chosen vehicle: the map returns to the plain layout', async () => {
    const { onTheMap, drawn, settled } = onAMap(aRoad, itsStations, runs);
    await settled();
    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    onTheMap.choice.chosen.set(null);
    TestBed.tick();

    expect(drawn('path.route-outline')).toHaveLength(0);
    expect(drawn('.route-stop')).toHaveLength(0);
    expect(drawn('path.vehicle-path.off-route')).toHaveLength(0);
  });

  it('shows the chosen vehicles kind, error, stops in order, route length, round trip, fuel and where it refuels', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.choice.chosen.set('id of f1');
    TestBed.tick();

    expect(onTheMap.choice.details()).toEqual({
      id: 'id of f1',
      name: 'f1',
      kind: 'Truck',
      error: null,
      savedPlace: null,
      stops: ['Ore in', 'Water out'],
      unpredictable: [],
      risks: [],
      routeLength: '100.3 m',
      roundTrip: '41.7 s',
      fuel: 'Coal',
      refuelsAt: ['Ore in, which hands out 0.0451 Coal a minute'],
    });
  });

  it('says why a leg has no predicted way, and that the route length is then not known', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, runs);
    await settled();

    onTheMap.choice.chosen.set('id of v1');
    TestBed.tick();

    expect(onTheMap.choice.details()).toEqual(
      expect.objectContaining({
        kind: 'Fluid truck',
        error: 'Unable to reach station',
        stops: ['Ore in', 'Water out', 'a path node without a truck station'],
        unpredictable: [
          'Water out → a path node without a truck station: two routes of equal length, so not predicted',
          'a path node without a truck station → Ore in: no path',
        ],
        routeLength: 'not known: a leg has no predicted way',
        roundTrip: 'not known: no truck station on its route has timed two of its docks',
        refuelsAt: [],
      }),
    );
  });
});

const vehicleRisk = (marks: Partial<VehicleRiskResponse>): VehicleRiskResponse => ({
  kind: 'stationUnreachable',
  vehicles: [],
  sitsAt: 'a station',
  from: null,
  stop: null,
  routeStops: [],
  position: null,
  numbers: [],
  fluidStation: null,
  waits: [],
  docking: [],
  heldUp: [],
  fuelStop: null,
  ...marks,
});

const unreachable = vehicleRisk({
  vehicles: ['id of cut off', 'id of cut off too'],
  sitsAt: 'Ore in',
  from: stop('Water out'),
  stop: stop('Ore in'),
  position: { x: 0, y: 0, z: 0 },
});

const incompatible = vehicleRisk({
  kind: 'incompatibleStation',
  vehicles: ['id of cut off'],
  sitsAt: 'Water out',
  stop: stop('Water out'),
  position: { x: 50, y: 0, z: 0 },
  fluidStation: true,
});

const withoutStops = vehicleRisk({
  kind: 'notEnoughStations',
  vehicles: ['id of cut off'],
  sitsAt: 'id of cut off',
  numbers: [{ name: 'stops', value: 0, unit: '' }],
});

const cutOff = (name: string, risks: VehicleRiskResponse[]) =>
  vehicle(name, {
    stops: [stop('Ore in'), stop('Water out')],
    legs: [
      leg('Ore in', 'Water out', {
        paths: ['there'],
        lengthMetres: 50,
        problem: null,
        problemText: null,
      }),
      leg('Water out', 'Ore in', {
        paths: [],
        lengthMetres: null,
        problem: 'noWay',
        problemText: 'no path',
      }),
    ],
    risks,
  });

const stopsTheVehicle = {
  source: 'Truck Test World, E2',
  sourceUrl: 'https://github.com/tmaartent/SatisfactoryLedger/issues/383',
  order: 'stopsTheVehicle',
  count: 1,
  notCheckedBecause: null,
} as const;

const atRisk: Fleet = {
  holdsVehiclePaths: true,
  vehicles: [
    vehicle('f1'),
    cutOff('cut off', [unreachable, incompatible, withoutStops]),
    cutOff('cut off too', [unreachable]),
  ],
  vehicleRiskKinds: [
    {
      ...stopsTheVehicle,
      kind: 'stationUnreachable',
      title: 'Station unreachable',
      summary: 'No way leads there.',
    },
    {
      ...stopsTheVehicle,
      kind: 'incompatibleStation',
      title: 'Incompatible station',
      summary: 'Nothing is moved.',
    },
  ],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
};

describe('vehiclesOnTheMap: the vehicle risks (BR-A30)', () => {
  const choosing = async (name: string, highlighted?: MapView['highlight']) => {
    const shown = onAMap(aRoad, itsStations, atRisk, highlighted);
    shown.openTab.set('vehicles');
    await shown.settled();
    shown.onTheMap.choice.chosen.set(`id of ${name}`);
    TestBed.tick();
    return { ...shown, choice: shown.onTheMap.choice };
  };

  const riskShownOn = async (name: string, fleet: string[], risk: VehicleRiskResponse) => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, {
      ...atRisk,
      vehicles: fleet.map((one) => cutOff(one, [risk])),
    });
    await settled();
    onTheMap.choice.chosen.set(`id of ${name}`);
    return onTheMap.choice.details()!.risks[0];
  };

  it('gives a risk of several vehicles as one object to each of them', async () => {
    const { choice } = await choosing('cut off');
    const [ofCutOff] = choice.details()!.risks;

    choice.chosen.set('id of cut off too');

    expect(ofCutOff.risk.kind).toBe('stationUnreachable');
    expect(choice.details()!.risks.map(({ risk }) => risk)).toEqual([ofCutOff.risk]);
    expect(choice.details()!.risks[0].risk).toBe(ofCutOff.risk);
  });

  it('counts the risks of each vehicle, one of several vehicles on each of them', async () => {
    const { choice } = await choosing('f1');

    const listing = choice.listing();
    expect(listing.state === 'ready' && listing.vehicles.map((one) => one.riskCount)).toEqual([
      3, 1, 0,
    ]);
  });

  it('says of an unreachable station the leg, the place and the vehicles', async () => {
    const { choice } = await choosing('cut off');

    expect(choice.details()?.risks[0]).toEqual(
      expect.objectContaining({
        order: 'Stops the vehicle',
        title: 'Station unreachable',
        summary: 'No way leads there.',
        about: 'Water out → Ore in',
        place: 'Ore in at 0, 0',
        sharedBy: 'cut off, cut off too',
      }),
    );
  });

  it('says of an incompatible station both forms', async () => {
    const { choice } = await choosing('cut off');

    expect(choice.details()?.risks[1]).toEqual(
      expect.objectContaining({
        about: 'a fluid truck station for a solid vehicle',
        place: 'Water out at 50, 0',
      }),
    );
  });

  it('says of a wait cycle who stands where and waits for whom, back to the first', async () => {
    const locked = vehicleRisk({
      kind: 'waitCycleAtIntersections',
      vehicles: ['id of a', 'id of b', 'id of c'],
      stop: stop('Ore in'),
      waits: [
        { stop: stop('Ore in'), vehicles: ['id of a', 'id of b'] },
        { stop: stop('Water out'), vehicles: ['id of c'] },
      ],
    });

    expect((await riskShownOn('a', ['a', 'b', 'c'], locked)).about).toBe(
      'a or b at Ore in waits for c at Water out, which waits for a or b at Ore in',
    );
  });

  it('says of a station on a through path who docks there and who is held up', async () => {
    const passed = vehicleRisk({
      kind: 'stationOnThroughPath',
      vehicles: ['id of a', 'id of b', 'id of c'],
      stop: stop('Ore in'),
      docking: ['id of a'],
      heldUp: ['id of b', 'id of c'],
    });

    expect((await riskShownOn('b', ['a', 'b', 'c'], passed)).about).toBe(
      'docking there: a; held up: b, c',
    );
  });

  it('says of a fuel stop that cannot keep up the need, what its belts could bring and each share', async () => {
    const short = vehicleRisk({
      kind: 'fuelStopCantKeepUp',
      vehicles: ['id of a', 'id of b'],
      stop: stop('Ore in'),
      numbers: [
        { name: 'needed', value: 52.25, unit: 'items/min' },
        { name: 'the belts could bring', value: 45, unit: 'items/min' },
      ],
      fuelStop: {
        fuel: 'Coal',
        shares: [
          { vehicle: 'id of a', perMinute: 30 },
          { vehicle: 'id of b', perMinute: 22.25 },
        ],
      },
    });

    const shown = await riskShownOn('a', ['a', 'b'], short);

    expect(shown.about).toBe(
      'Coal: needed 52.25/min, the belts could bring 45/min; shares: a 30/min, b 22.25/min',
    );
    expect(shown.numbers).toEqual([]);
  });

  it('lists the kinds of vehicle risk, each with why it was not checked, or not in full', async () => {
    const { onTheMap, settled } = onAMap(aRoad, itsStations, {
      ...atRisk,
      vehicleRiskKinds: [
        { ...atRisk.vehicleRiskKinds[0], notCheckedBecause: '1 legacy path was skipped.' },
        atRisk.vehicleRiskKinds[1],
      ],
    });
    await settled();

    const listing = onTheMap.choice.listing();
    const kinds = listing.state === 'ready' ? listing.riskKinds : [];
    expect(kinds.map(({ title, notCheckedBecause }) => [title, notCheckedBecause])).toEqual([
      ['Station unreachable', '1 legacy path was skipped.'],
      [atRisk.vehicleRiskKinds[1].title, null],
    ]);
  });

  it('says a vehicle without stops has no place', async () => {
    const { choice } = await choosing('cut off');

    expect(choice.details()?.risks[2].place).toBe('The vehicle, place not known (it has no stops)');
  });

  it('rings the place of the chosen risk and frames it', async () => {
    const highlighted = vi.fn<MapView['highlight']>();
    const { choice, drawn } = await choosing('cut off', highlighted);
    highlighted.mockClear();

    choice.pickedRisk.set(unreachable);
    TestBed.tick();

    expect(drawn('path.picked-risk-place')).toHaveLength(1);
    expect(highlighted).toHaveBeenCalledOnce();
    expect(highlighted.mock.calls[0][0].bounds.getCenter().equals(L.latLng(0, 0))).toBe(true);
  });

  it('dashes the routes of the vehicles the chosen risk concerns in their colours, side by side where they share a path', async () => {
    const { choice, drawn } = await choosing('cut off');
    expect(drawn('path.route-outline.dashed')).toHaveLength(0);

    choice.pickedRisk.set(unreachable);
    TestBed.tick();

    const dashed = [...drawn('path.route-outline.dashed')];
    expect(dashed.map((line) => line.getAttribute('stroke'))).toEqual(['#ffca28', '#9ccc65']);
    expect(new Set(dashed.map((line) => line.getAttribute('stroke-dashoffset'))).size).toBe(2);
    expect(drawn('path.route-outline:not(.dashed)')).toHaveLength(0);
  });

  it('outlines the route without dashes when the chosen risk concerns one vehicle', async () => {
    const { choice, drawn } = await choosing('cut off');

    choice.pickedRisk.set(incompatible);
    TestBed.tick();

    expect(drawn('path.route-outline').length).toBeGreaterThan(0);
    expect(drawn('path.route-outline.dashed')).toHaveLength(0);
  });

  it('gives each vehicle a whole dash on a shared path however short it is', async () => {
    const drivesThere = (name: string) =>
      vehicle(name, {
        stops: [stop('Ore in')],
        legs: [
          leg('Ore in', 'Ore in', {
            paths: ['short'],
            lengthMetres: 3,
            problem: null,
            problemText: null,
          }),
        ],
        risks: [shared],
      });
    const shared = vehicleRisk({ vehicles: ['id of a', 'id of b', 'id of c'] });
    const { onTheMap, drawn, openTab, settled } = onAMap([path('short', 0, 3)], itsStations, {
      ...atRisk,
      vehicles: ['a', 'b', 'c'].map(drivesThere),
    });
    openTab.set('vehicles');
    await settled();
    onTheMap.choice.chosen.set('id of a');
    TestBed.tick();

    onTheMap.choice.pickedRisk.set(shared);
    TestBed.tick();

    const dashes = [...drawn('path.route-outline.dashed')].map((line) =>
      ['pathLength', 'stroke-dasharray', 'stroke-dashoffset'].map((name) =>
        line.getAttribute(name),
      ),
    );
    expect(dashes).toEqual([
      ['3', '1 2', '0'],
      ['3', '1 2', '-1'],
      ['3', '1 2', '-2'],
    ]);
  });

  it('switches the vehicle paths on again for a chosen vehicle risk', async () => {
    const { onTheMap, choice, drawn } = await choosing('cut off');
    onTheMap.shown.set(false);
    TestBed.tick();
    expect(drawn('path.vehicle-path')).toHaveLength(0);

    choice.pickedRisk.set(unreachable);
    TestBed.tick();

    expect(onTheMap.shown()).toBe(true);
    expect(drawn('path.vehicle-path')).toHaveLength(aRoad.length);
  });

  it('shows the chosen risk on the map only while the Vehicles tab is open', async () => {
    const { choice, drawn, openTab } = await choosing('cut off');
    choice.pickedRisk.set(unreachable);

    openTab.set('path-design');
    TestBed.tick();

    expect(drawn('path.picked-risk-place')).toHaveLength(0);
    expect(drawn('path.route-outline.dashed')).toHaveLength(0);
  });

  it('lets go of the chosen risk with its vehicle', async () => {
    const { choice, drawn } = await choosing('cut off');
    choice.pickedRisk.set(unreachable);
    TestBed.tick();

    choice.chosen.set('id of f1');
    TestBed.tick();

    expect(choice.riskFacts()).toBeNull();
    expect(drawn('path.picked-risk-place')).toHaveLength(0);
  });
});

describe('vehiclesOnTheMap: while the flow analysis is still being worked out', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  const fuelStop = vehicleRisk({
    kind: 'fuelStopCantKeepUp',
    vehicles: ['id of cut off'],
    stop: stop('Ore in'),
  });
  const pending: Fleet = { ...atRisk, flowAnalysisPending: true };
  const analysed: Fleet = {
    ...atRisk,
    vehicles: [cutOff('cut off', [fuelStop, unreachable, incompatible])],
  };

  const waiting = async (...answers: (Fleet | Error)[]) => {
    const ask = vi.fn(async () => {
      const answer = structuredClone(answers.length > 1 ? answers.shift()! : answers[0]);
      if (answer instanceof Error) throw answer;
      return answer;
    });
    const highlighted = vi.fn<MapView['highlight']>();
    const { onTheMap, openTab } = onAMap(aRoad, itsStations, ask, highlighted);
    openTab.set('vehicles');
    const after = async (milliseconds: number) => {
      await vi.advanceTimersByTimeAsync(milliseconds);
      TestBed.tick();
    };
    await after(0);
    return { choice: onTheMap.choice, ask, after, highlighted };
  };

  it('asks again and shows the fuel stops once they are worked out, then asks no more', async () => {
    const { choice, ask, after } = await waiting(pending, pending, analysed);
    choice.chosen.set('id of cut off');
    expect(choice.details()?.risks.map(({ risk }) => risk.kind)).not.toContain(
      'fuelStopCantKeepUp',
    );

    await after(4000);
    expect(choice.details()?.risks.map(({ risk }) => risk.kind)).toContain('fuelStopCantKeepUp');

    await after(60_000);
    expect(ask).toHaveBeenCalledTimes(3);
  });

  it('keeps the chosen vehicle and its picked risk when a fuel stop moves the risk along the list, and leaves the map where it is', async () => {
    const { choice, after, highlighted } = await waiting(pending, analysed);
    choice.chosen.set('id of cut off');
    TestBed.tick();
    choice.pickedRisk.set(choice.details()!.risks[1].risk);
    TestBed.tick();
    highlighted.mockClear();

    await after(2000);

    expect(choice.details()?.risks).toHaveLength(3);
    expect(choice.riskFacts()?.risk.kind).toBe('incompatibleStation');
    expect(highlighted).not.toHaveBeenCalled();
  });

  it('keeps the chosen vehicle chosen when a fuel stop found for it moves its row up', async () => {
    const fleet = (risks: VehicleRiskResponse[]): Fleet => ({
      ...atRisk,
      vehicles: [vehicle('a1'), cutOff('cut off', risks)],
      vehicleRiskKinds: [
        {
          ...atRisk.vehicleRiskKinds[0],
          kind: 'fuelStopCantKeepUp',
          title: "Fuel stop can't keep up",
        },
      ],
    });
    const { choice, after } = await waiting(
      { ...fleet([]), flowAnalysisPending: true },
      fleet([fuelStop]),
    );
    const names = () => {
      const listing = choice.listing();
      return listing.state === 'ready' ? listing.vehicles.map(({ name }) => name) : [];
    };
    choice.chosen.set('id of cut off');
    expect(names()).toEqual(['a1', 'cut off']);

    await after(2000);

    expect(names()).toEqual(['cut off', 'a1']);
    expect(choice.chosen()).toBe('id of cut off');
    expect(choice.details()?.risks).toHaveLength(1);
  });

  it('says why when asking again fails, and asks no more', async () => {
    const { choice, ask, after } = await waiting(pending, new Error('The API is gone'));

    await after(60_000);

    expect(choice.listing()).toEqual(
      expect.objectContaining({ state: 'failed', reason: 'The API is gone' }),
    );
    expect(ask).toHaveBeenCalledTimes(2);
  });

  it('asks no more when the page is left', async () => {
    const { ask } = await waiting(pending);

    TestBed.resetTestingModule();
    await vi.advanceTimersByTimeAsync(60_000);

    expect(ask).toHaveBeenCalledTimes(1);
  });
});

const designRisk = (
  marks: Partial<VehiclePathDesignRiskResponse>,
): VehiclePathDesignRiskResponse => ({
  kind: 'deadEnd',
  sitsAt: 'a node',
  paths: [],
  position: null,
  numbers: [],
  unused: false,
  station: null,
  way: null,
  nearestStation: null,
  ...marks,
});

const roadEnd = designRisk({
  sitsAt: 'the end',
  paths: ['there'],
  position: { x: 50, y: 0, z: 0 },
  way: 'onlyArrive',
});

const loneStation = designRisk({
  kind: 'stationOffThePaths',
  sitsAt: 'lone',
  position: { x: 200, y: 0, z: 0 },
  numbers: [{ name: 'nearest path node', value: 22.4, unit: 'm' }],
  station: 'Lone <b>',
});

const halfBuilt = designRisk({
  sitsAt: 'half-built end',
  paths: ['half-built'],
  position: { x: 140, y: 0, z: 0 },
  unused: true,
  way: 'onlyLeave',
});

const theDeadEnds: VehiclePathDesignRisksResponse['kinds'][number] = {
  kind: 'deadEnd',
  title: 'Dead end',
  summary: 'Paths end here.',
  source: 'Truck Test World, B5',
  sourceUrl: 'https://github.com/tmaartent/SatisfactoryLedger/issues/383',
  order: 'stopsVehicles',
  count: 2,
  notCheckedBecause: null,
};

const aReport: VehiclePathDesignRisksResponse = {
  risks: [loneStation, roadEnd, halfBuilt],
  kinds: [
    { ...theDeadEnds, kind: 'stationOffThePaths', title: 'Station off the paths', count: 1 },
    theDeadEnds,
  ],
  notCheckedBecause: null,
};

describe('vehiclesOnTheMap: the vehicle path design risks (BR-A29)', () => {
  const withRisks = async (highlighted?: MapView['highlight']) => {
    const shown = onAMap(aRoad, itsStations, runs, highlighted, aReport);
    await shown.settled();
    const dots = () =>
      [...shown.element.querySelectorAll('.design-risk')].map((dot) => dot.getAttribute('title'));
    return { ...shown, dots };
  };

  it('marks each listed risk of a ticked kind while the Path design tab is open', async () => {
    const { onTheMap, openTab, dots } = await withRisks();
    const [lone, end] = ['Lone <b> at 200, 0', 'Path node at 50, 0: paths only arrive'];
    expect(dots()).toEqual([lone, end]);

    onTheMap.design.showUnused.set(true);
    TestBed.tick();
    expect(dots()).toEqual([lone, end, 'Path node at 140, 0: paths only leave']);

    onTheMap.design.unticked.set(new Set(['deadEnd']));
    TestBed.tick();
    expect(dots()).toEqual([lone]);

    openTab.set('vehicles');
    TestBed.tick();
    expect(dots()).toEqual([]);
  });

  it('lights the chosen risks paths, rings its place and frames both, while the tab is open', async () => {
    const highlighted = vi.fn<MapView['highlight']>();
    const { onTheMap, openTab, drawn } = await withRisks(highlighted);

    onTheMap.design.picked.set(roadEnd);
    TestBed.tick();

    expect(drawn('path.picked-risk')).toHaveLength(1);
    expect(drawn('path.picked-risk')[0].getAttribute('stroke')).toBe('#ffeb3b');
    expect(drawn('path.picked-risk-place')).toHaveLength(1);
    expect(highlighted).toHaveBeenCalledOnce();
    const [{ bounds }] = highlighted.mock.calls[0];
    expect([bounds.getWest(), bounds.getEast()]).toEqual([0, 50]);

    openTab.set('vehicles');
    TestBed.tick();
    expect(drawn('path.picked-risk')).toHaveLength(0);
    expect(drawn('path.picked-risk-place')).toHaveLength(0);
  });

  it('switches the vehicle paths on again for a chosen path design risk', async () => {
    const { onTheMap, drawn } = await withRisks();
    onTheMap.shown.set(false);
    TestBed.tick();

    onTheMap.design.picked.set(roadEnd);
    TestBed.tick();

    expect(onTheMap.shown()).toBe(true);
    expect(drawn('path.vehicle-path')).toHaveLength(aRoad.length);
  });

  it('rings a station off the paths, with no path to light', async () => {
    const { onTheMap, drawn } = await withRisks();

    onTheMap.design.picked.set(loneStation);
    TestBed.tick();

    expect(drawn('path.picked-risk')).toHaveLength(0);
    expect(drawn('path.picked-risk-place')).toHaveLength(1);
  });

  it('chooses the risk whose mark is clicked, and says its order, title, summary and place', async () => {
    const { onTheMap, element } = await withRisks();
    expect(onTheMap.design.details()).toBeNull();

    click(element.querySelectorAll('.design-risk')[1]);
    TestBed.tick();

    expect(onTheMap.design.details()).toEqual({
      order: 'Stops vehicles',
      title: 'Dead end',
      summary: 'Paths end here.',
      place: 'Path node at 50, 0: paths only arrive',
    });
  });

  it('chooses no risk whose mark is clicked while an area is being chosen', async () => {
    const { onTheMap, element, choosingAnArea } = await withRisks();
    choosingAnArea.set(true);

    click(element.querySelectorAll('.design-risk')[1]);
    TestBed.tick();

    expect(onTheMap.design.picked()).toBeNull();
  });

  it('unlights a risk on an unused network when those are hidden again', async () => {
    const { onTheMap, drawn } = await withRisks();
    onTheMap.design.showUnused.set(true);
    onTheMap.design.picked.set(halfBuilt);
    TestBed.tick();
    expect(drawn('path.picked-risk')).toHaveLength(1);

    onTheMap.design.showUnused.set(false);
    TestBed.tick();
    expect(drawn('path.picked-risk')).toHaveLength(0);
    expect(onTheMap.design.details()).toBeNull();
  });
});
