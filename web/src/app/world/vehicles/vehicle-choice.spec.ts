import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { VehicleRiskKind } from '../../api/models/vehicle-risk-kind';
import { VehicleRiskOrder } from '../../api/models/vehicle-risk-order';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { Fleet, Vehicle } from './fleet';
import { answered } from './fleet.testing';
import { VehicleChoiceOf, VehicleShapes } from './vehicle-choice';
import { vehicleRiskChoice } from './vehicle-risk-choice';

const noDesign = async () => ({
  status: 200,
  body: { risks: [], kinds: [], notCheckedBecause: null },
});

const vehicle = (id: string): Vehicle => ({
  id,
  type: 'truck',
  typeName: 'Truck',
  name: id,
  error: null,
  fuel: null,
  stops: [],
  legs: [],
  routeLengthMetres: null,
  roundTripSeconds: null,
  refuelsAt: [],
  risks: [],
});

const twoTrucks: Fleet = {
  holdsVehiclePaths: true,
  vehicles: [vehicle('coal truck'), vehicle('ore truck')],
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
};

const nowhere: VehicleShapes = {
  vehiclePaths: [],
  truckStations: [],
  vehicles: [],
  holdsSavedPlaces: true,
};

async function choiceOfTwoTrucks(
  answer: () => Promise<{ status: number; body: Fleet }> = async () => ({
    status: 200,
    body: twoTrucks,
  }),
  of: Partial<VehicleChoiceOf> = {},
) {
  const api = {
    invoke$Response: async (fn: unknown) => {
      if (fn !== getVehicles) return noDesign();
      const { status, body } = await answer();
      return { status, body: answered(body) };
    },
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const { choice } = TestBed.runInInjectionContext(() =>
    vehicleRiskChoice({
      snapshot: () => ({ id: 's1' }),
      shapes: () => nowhere,
      itemName: (item) => item,
      openTab: () => undefined,
      ...of,
    }),
  );
  await TestBed.inject(ApplicationRef).whenStable();
  return choice;
}

describe('vehicleChoice: selecting a vehicle from outside the list', () => {
  it('chooses the vehicle as the list does', async () => {
    const choice = await choiceOfTwoTrucks();

    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
    expect(choice.details()?.name).toBe('ore truck');
  });

  it('keeps a vehicle chosen that is selected again', async () => {
    const choice = await choiceOfTwoTrucks();

    choice.select('ore truck');
    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
  });

  it('goes from the chosen vehicle to another one', async () => {
    const choice = await choiceOfTwoTrucks();
    choice.chosen.set('coal truck');

    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
  });

  it('asks the list to show the row at every selection, also of the vehicle already chosen', async () => {
    const choice = await choiceOfTwoTrucks();
    expect(choice.asksToShowTheRow()).toBe(false);

    choice.select('ore truck');
    expect(choice.asksToShowTheRow()).toBe(true);

    choice.asksToShowTheRow.set(false);
    choice.select('ore truck');
    expect(choice.asksToShowTheRow()).toBe(true);
  });
});

const riskOf = (kind: VehicleRiskKind, id: string): VehicleRiskResponse => ({
  kind,
  vehicles: [id],
  sitsAt: 'mine',
  from: null,
  stop: null,
  position: null,
  routeStops: [],
  numbers: [],
  fluidStation: null,
  waits: [],
  docking: [],
  heldUp: [],
  fuelStop: null,
});

const kindOfRisk = (
  kind: VehicleRiskKind,
  order: VehicleRiskOrder,
): Fleet['vehicleRiskKinds'][number] => ({
  kind,
  title: kind,
  summary: '',
  source: '',
  sourceUrl: '',
  order,
  count: 1,
  notCheckedBecause: null,
});

const mixedFleet: Fleet = {
  ...twoTrucks,
  vehicles: [
    vehicle('ant'),
    { ...vehicle('bee'), error: 'Out of fuel' },
    { ...vehicle('cat'), risks: [riskOf('stationOnThroughPath', 'cat')] },
    { ...vehicle('dog'), risks: [riskOf('stationUnreachable', 'dog')] },
  ],
  vehicleRiskKinds: [
    kindOfRisk('stationUnreachable', 'stopsTheVehicle'),
    kindOfRisk('stationOnThroughPath', 'delays'),
  ],
};

describe('vehicleChoice: the order of the vehicles', () => {
  it('lists the vehicles with a risk first, then the ones with a saved error, each in its own colour', async () => {
    const choice = await choiceOfTwoTrucks(async () => ({ status: 200, body: mixedFleet }));

    const listing = choice.listing();
    const listed = listing.state === 'ready' ? listing.vehicles : [];
    expect(listed.map(({ name, colour }) => [name, colour])).toEqual([
      ['dog', '#f06292'],
      ['cat', '#9ccc65'],
      ['bee', '#ffca28'],
      ['ant', '#26c6da'],
    ]);
  });
});

describe('vehicleChoice: the names of the stops', () => {
  const coalIn = { node: 'node of a', station: 'station a', name: 'Coal in', fluid: false };
  const oreOut = { node: 'node of b', station: 'station b', name: 'Ore out', fluid: false };

  it('names them while the map is still loading, in its legs, its risks and where it refuels too', async () => {
    const between = { ...riskOf('stationUnreachable', 'ore truck'), from: coalIn, stop: oreOut };
    const fleet: Fleet = {
      ...twoTrucks,
      vehicles: [
        {
          ...vehicle('ore truck'),
          stops: [coalIn, oreOut],
          legs: [
            {
              from: coalIn,
              to: oreOut,
              paths: [],
              lengthMetres: null,
              problem: 'noWay',
              problemText: 'no path',
            },
          ],
          refuelsAt: [coalIn],
          risks: [between],
        },
      ],
      vehicleRiskKinds: [kindOfRisk('stationUnreachable', 'stopsTheVehicle')],
    };
    const choice = await choiceOfTwoTrucks(async () => ({ status: 200, body: fleet }), {
      shapes: () => undefined,
    });

    choice.select('ore truck');

    expect(choice.details()).toMatchObject({
      stops: ['Coal in', 'Ore out'],
      unpredictable: ['Coal in → Ore out: no path'],
      refuelsAt: ['Coal in'],
      risks: [{ about: 'Coal in → Ore out' }],
    });
  });

  it('calls a truck station without a name by its form, and says where there is none', async () => {
    const stops = [
      { ...coalIn, name: '' },
      { ...oreOut, name: '', fluid: true },
      { node: 'crossing', station: null, name: null, fluid: null },
    ];
    const fleet = { ...twoTrucks, vehicles: [{ ...vehicle('ore truck'), stops }] };
    const choice = await choiceOfTwoTrucks(async () => ({ status: 200, body: fleet }));

    choice.select('ore truck');

    expect(choice.details()?.stops).toEqual([
      'Truck station',
      'Fluid truck station',
      'a path node without a truck station',
    ]);
  });
});

describe('vehicleChoice: the vehicles whose route drives over a path', () => {
  const stop = { node: 'node', station: null, name: null, fluid: null };
  const leg = (...paths: string[]) => ({
    from: stop,
    to: stop,
    paths,
    lengthMetres: 10,
    problem: null,
    problemText: null,
  });
  const onOneRoad: Fleet = {
    ...twoTrucks,
    vehicles: [
      { ...vehicle('coal truck'), legs: [leg('quarry', 'road'), leg('road')] },
      { ...vehicle('ore truck'), legs: [leg('mine')] },
      {
        ...vehicle('water'),
        name: '',
        type: 'fluidTruck',
        typeName: 'Fluid truck',
        legs: [leg('lake'), leg('road')],
      },
    ],
  };
  const answering = (body: Fleet) => async () => ({ status: 200, body });

  it('names every vehicle of a path several routes drive once, with its type and the colour of the list', async () => {
    const choice = await choiceOfTwoTrucks(answering(onOneRoad));

    const listing = choice.listing();
    const colours = listing.state === 'ready' ? listing.vehicles.map(({ colour }) => colour) : [];
    expect(choice.vehiclesOver('road')).toMatchObject([
      { id: 'coal truck', name: 'coal truck', kind: 'Truck', colour: colours[0] },
      { id: 'water', name: 'Unnamed', kind: 'Fluid truck', colour: colours[2] },
    ]);
  });

  it('names them in the order of the answer, whatever risks they have', async () => {
    const legs = [leg('road')];
    const choice = await choiceOfTwoTrucks(
      answering({
        ...mixedFleet,
        vehicles: mixedFleet.vehicles.map((vehicle) => ({ ...vehicle, legs })),
      }),
    );

    expect(choice.vehiclesOver('road')?.map(({ id }) => id)).toEqual(['ant', 'bee', 'cat', 'dog']);
  });

  it('knows no vehicle for a path none drives', async () => {
    const choice = await choiceOfTwoTrucks(answering(onOneRoad));

    expect(choice.vehiclesOver('unused road')).toEqual([]);
  });

  it("doesn't know the vehicles while their answer is pending", () => {
    const api = { invoke$Response: () => new Promise(() => undefined) };
    TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
    const { choice } = TestBed.runInInjectionContext(() =>
      vehicleRiskChoice({
        snapshot: () => ({ id: 's1' }),
        shapes: () => nowhere,
        itemName: (item) => item,
        openTab: () => undefined,
      }),
    );
    TestBed.tick();

    expect(choice.listing().state).toBe('pending');
    expect(choice.vehiclesOver('road')).toBeNull();
  });

  it("doesn't know the vehicles when their answer failed", async () => {
    const choice = await choiceOfTwoTrucks(async () => {
      throw new Error('no connection');
    });

    expect(choice.listing().state).toBe('failed');
    expect(choice.vehiclesOver('road')).toBeNull();
  });

  it("doesn't know the vehicles of a snapshot read without vehicle paths", async () => {
    const choice = await choiceOfTwoTrucks(
      answering({ ...onOneRoad, holdsVehiclePaths: false, vehicles: [] }),
    );

    expect(choice.vehiclesOver('road')).toBeNull();
  });
});

describe('vehicleChoice: where the vehicles stood', () => {
  const stood = (id: string, x: number): VehicleShapes['vehicles'][number] => ({
    id,
    type: 'truck',
    place: { x, y: 0, z: 10 },
    yaw: 90,
  });
  const bothStood: VehicleShapes = {
    ...nowhere,
    vehicles: [stood('ore truck', 500), stood('coal truck', 20)],
  };
  const answeredTwoTrucks = async () => ({ status: 200, body: twoTrucks });
  const nearby = { lists: () => true, holds: ({ x }: { x: number }) => x < 100 };

  it('gives each listed vehicle its saved place, with its name, type and colour in the list', async () => {
    const choice = await choiceOfTwoTrucks(answeredTwoTrucks, { shapes: () => bothStood });

    const listing = choice.listing();
    const colours = listing.state === 'ready' ? listing.vehicles.map(({ colour }) => colour) : [];
    expect(choice.standing()).toMatchObject([
      { id: 'ore truck', kind: 'Truck', colour: colours[1], place: { x: 500 }, yaw: 90 },
      { id: 'coal truck', kind: 'Truck', colour: colours[0], place: { x: 20 }, yaw: 90 },
    ]);
  });

  it('leaves out the vehicles that stood outside its area, and says so in their details', async () => {
    const choice = await choiceOfTwoTrucks(answeredTwoTrucks, {
      shapes: () => bothStood,
      area: nearby,
    });

    expect(choice.standing().map(({ id }) => id)).toEqual(['coal truck']);
    choice.select('ore truck');
    expect(choice.details()?.savedPlace).toBe('Stood outside this area when the game was saved');
  });

  it('knows none when the vehicles could not be worked out', async () => {
    const choice = await choiceOfTwoTrucks(() => Promise.reject(new Error('no connection')), {
      shapes: () => bothStood,
    });

    expect(choice.standing()).toEqual([]);
  });

  it('asks to import the save again only for a snapshot from before saved places were read', async () => {
    const shapes = signal<VehicleShapes | undefined>(undefined);
    const choice = await choiceOfTwoTrucks(answeredTwoTrucks, { shapes });
    expect(choice.asksToImportAgain()).toBe(false);

    shapes.set(nowhere);
    expect(choice.asksToImportAgain()).toBe(false);

    shapes.set({ ...nowhere, holdsSavedPlaces: false });
    expect(choice.asksToImportAgain()).toBe(true);
  });

  it("doesn't ask to import the save again in an area", async () => {
    const choice = await choiceOfTwoTrucks(answeredTwoTrucks, {
      shapes: () => ({ ...nowhere, holdsSavedPlaces: false }),
      area: nearby,
    });

    expect(choice.asksToImportAgain()).toBe(false);
  });
});
