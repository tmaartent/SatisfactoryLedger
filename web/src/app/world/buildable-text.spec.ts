import { BottleneckFinding } from '../api/models/bottleneck-finding';
import { DronePortFinding } from '../api/models/drone-port-finding';
import { GeneratorFinding } from '../api/models/generator-finding';
import { MachineFinding } from '../api/models/machine-finding';
import { MapConveyor } from '../api/models/map-conveyor';
import { MapTruckStation } from '../api/models/map-truck-station';
import { TruckStationFinding } from '../api/models/truck-station-finding';
import { BuildableFacts, buildableText } from './buildable-text';

const nothingFound: BuildableFacts = {
  analysis: undefined,
  truckStations: [],
  factories: [],
};

const belt = (looks: Partial<MapConveyor> = {}): MapConveyor => ({
  id: 'belt-1',
  className: 'Build_ConveyorBeltMk1_C',
  kind: 'belt',
  contents: null,
  curve: [],
  looseEnds: 0,
  ...looks,
});

const bottleneck: BottleneckFinding = {
  id: 'belt-1',
  className: 'Build_ConveyorBeltMk1_C',
  approximate: false,
  capacity: 60,
  flow: 60,
  offeredMore: 15,
  position: null,
};

const analysed = (findings: Partial<NonNullable<BuildableFacts['analysis']>>): BuildableFacts => ({
  ...nothingFound,
  analysis: {
    bottlenecks: [],
    pipeFlows: [],
    machines: [],
    generators: [],
    dronePorts: [],
    truckStations: [],
    ...findings,
  },
});

const itemName = (item: string) => `name of ${item}`;

describe('what a pressed belt, lift or pipe says', () => {
  it('says how much a bottleneck carries of what it can, and how much more is offered (BR-A12)', () => {
    const says = buildableText(analysed({ bottlenecks: [bottleneck] }), itemName);

    expect(says.conveyor(belt()).bottleneck).toBe('carries 60/min of 60/min, 15/min more offered');
  });

  it('says nothing of a bottleneck on a belt that is none', () => {
    const says = buildableText(analysed({ bottlenecks: [bottleneck] }), itemName);

    expect(says.conveyor(belt({ id: 'belt-2' })).bottleneck).toBeNull();
  });

  it('says a belt has one end, or both, connected to nothing', () => {
    const says = buildableText(nothingFound, itemName);

    expect(says.conveyor(belt({ looseEnds: 1 })).looseEnds).toBe('One end connected to nothing');
    expect(says.conveyor(belt({ looseEnds: 2 })).looseEnds).toBe('Both ends connected to nothing');
    expect(says.conveyor(belt()).looseEnds).toBeNull();
  });

  it('says what is on a belt, and what is in a pipe in m³, at the save', () => {
    const says = buildableText(nothingFound, itemName);
    const contents = { Desc_Water_C: 12 };

    expect(says.conveyor(belt({ contents })).contents).toEqual({ label: 'On it', contents });
    expect(says.conveyor(belt({ kind: 'pipe', contents })).contents).toEqual({
      label: 'In it (m³)',
      contents,
    });
    expect(says.conveyor(belt()).contents).toBeNull();
  });

  it("says in the model what a pipe's network takes in, from what the save does not keep (BR-A6)", () => {
    const says = buildableText(
      analysed({
        pipeFlows: [
          { id: 'pipe-1', ofNetwork: true, capacity: null, perMinute: { Desc_Water_C: 300 } },
        ],
      }),
      itemName,
    );

    expect(says.conveyor(belt({ id: 'pipe-1', kind: 'pipe' })).inTheModel).toEqual({
      label: 'In the model',
      text: 'its network takes in name of Desc_Water_C 300 m³/min',
    });
    expect(says.conveyor(belt()).inTheModel).toBeNull();
  });

  it('says how far a pipe climbs above the max head lift (BR-A22)', () => {
    const says = buildableText(nothingFound, itemName);
    const pipe = belt({ kind: 'pipe', headLift: { status: 'shortOfHeadLift', metres: 4.3 } });

    expect(says.conveyor(pipe).headLift).toBe('Head lift: 4.3 m short: fluid may not get across');
    expect(says.conveyor(belt()).headLift).toBeNull();
  });
});

const smelter: MachineFinding = {
  id: 'smelter-1',
  className: 'Build_SmelterMk1_C',
  recipe: 'Recipe_IngotIron_C',
  approximate: false,
  limit: 'starved',
  limitingItem: 'Desc_OreIron_C',
  starvedOf: {},
  blockedOn: {},
  position: null,
  utilisation: 0.5,
};

const coalGenerator: GeneratorFinding = {
  id: 'generator-1',
  className: 'Build_GeneratorCoal_C',
  fuel: 'Desc_Coal_C',
  approximate: false,
  limit: 'none',
  limitingItem: null,
  starvedOf: {},
  blockedOn: {},
  position: null,
  utilisation: 1,
};

const dronePort: DronePortFinding = {
  id: 'port-1',
  className: 'Build_DroneStation_C',
  fuel: 'Desc_PackagedRocketFuel_C',
  approximate: false,
  burns: null,
  supplied: 0,
  noDroneRefuels: true,
  position: null,
};

const truckStation: MapTruckStation = {
  id: 'station-1',
  name: 'Coal stop',
  cargo: [],
  fluid: false,
  unloads: false,
  fuel: 'Desc_Coal_C',
  fuelInSlot: null,
  fuelPerMinute: 2,
  holds: null,
  place: { x: 0, y: 0, z: 0 },
  refuelling: 'known',
  unused: false,
  vehiclePathNetwork: 0,
  vehicles: [],
};

const truckStationFinding: TruckStationFinding = {
  id: 'station-1',
  className: 'Build_TruckStation_C',
  fuel: 'Desc_Coal_C',
  approximate: false,
  burns: 2,
  supplied: 1,
  noVehicleRefuels: false,
  position: null,
};

describe('what a pressed building says', () => {
  it('says how a machine runs, and how far (BR-A11)', () => {
    const says = buildableText(analysed({ machines: [smelter] }), itemName);

    expect(says.building('smelter-1').status).toBe('Starved · 50%');
  });

  it('says nothing of how a building runs before the analysis', () => {
    const says = buildableText(nothingFound, itemName);

    expect(says.building('smelter-1').status).toBeNull();
  });

  it('says what a generator burns and how it runs (BR-A15)', () => {
    const says = buildableText(analysed({ generators: [coalGenerator] }), itemName);

    expect(says.building('generator-1')).toMatchObject({
      burns: 'Desc_Coal_C',
      status: 'Running · 100%',
    });
    expect(says.building('smelter-1').burns).toBeNull();
  });

  it('says in the model that no drone refuels at a drone port (BR-A16)', () => {
    const says = buildableText(analysed({ dronePorts: [dronePort] }), itemName);

    expect(says.building('port-1')).toMatchObject({
      station: [],
      inTheModel: {
        label: 'In the model',
        text: 'No drone refuels here: its name of Desc_PackagedRocketFuel_C burns nothing',
      },
    });
  });

  it("says a truck station's name and record, with what its vehicles burn in the model (BR-A28)", () => {
    const says = buildableText(
      { ...analysed({ truckStations: [truckStationFinding] }), truckStations: [truckStation] },
      itemName,
    );

    expect(says.building('station-1')).toMatchObject({
      station: [
        'Coal stop',
        'Loads · Solid · no cargo seen in the save',
        'Vehicles burn name of Desc_Coal_C 2/min · gets 1',
        'No vehicle that drives by itself stops here',
      ],
      inTheModel: null,
    });
  });

  it("says a truck station's record before the analysis", () => {
    const says = buildableText({ ...nothingFound, truckStations: [truckStation] }, itemName);

    expect(says.building('station-1').station).toContain(
      'Hands out 2 name of Desc_Coal_C a minute',
    );
  });

  it('says which factory a machine belongs to (BR-W5)', () => {
    const says = buildableText(
      {
        ...nothingFound,
        factories: [
          { factoryId: 'f-1', name: 'Iron', machines: [{ id: 'smelter-1', owner: 'f-1' }] },
        ],
      },
      itemName,
    );

    expect(says.building('smelter-1').owner?.owner.name).toBe('Iron');
    expect(says.building('generator-1').owner).toBeUndefined();
  });
});
