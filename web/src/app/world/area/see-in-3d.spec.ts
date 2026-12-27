import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { MapConveyor } from '../../api/models/map-conveyor';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { choiceFrom, linkTo } from './see-in-3d';

const junction: RailDesignRiskResponse = {
  kind: 'junctionGuardedByBlockSignals',
  site: 'block',
  sitsAt: 'block 7',
  tracks: ['main'],
  signalsInError: [],
  position: { x: 3047.2, y: -1576.4, z: 54.5 },
  numbers: [],
  unused: false,
  trains: [],
  signals: [],
  nearestStation: null,
};

const doesNotFit: TrainRiskResponse = {
  kind: 'doesNotFitAfterPathSignal',
  site: 'signal',
  sitsAt: 'signal 3',
  trains: ['coal', 'ore'],
  tracks: ['main'],
  position: { x: 2810, y: -1739, z: 55 },
  numbers: [],
  heldUp: [],
  from: null,
  to: null,
  standing: null,
};

const pumpWithoutPower: DesignRiskResponse = {
  kind: 'pumpWithoutPower',
  machines: [],
  numbers: [],
  piece: 'Build_PipelinePump_C_1',
  pieceClassName: 'Build_PipelinePump_C',
  placement: null,
  position: { x: -2974.5, y: -675.2, z: -14.3 },
  unconnected: false,
};

const roadEnd: VehiclePathDesignRiskResponse = {
  kind: 'deadEnd',
  sitsAt: 'node 4',
  paths: ['ramp'],
  position: { x: 2206.6, y: -1780.5, z: 76.4 },
  numbers: [],
  unused: true,
  station: null,
  way: 'onlyArrive',
  nearestStation: null,
};

const unreachable: VehicleRiskResponse = {
  kind: 'stationUnreachable',
  vehicles: ['id of f1'],
  sitsAt: 'Ore in',
  from: null,
  stop: null,
  routeStops: [],
  position: { x: 2258, y: -1920, z: 70 },
  numbers: [],
  fluidStation: null,
  waits: [],
  docking: [],
  heldUp: [],
  fuelStop: null,
};

const looseBelt: MapConveyor = {
  id: 'Build_ConveyorBeltMk6_C_1',
  className: 'Build_ConveyorBeltMk6_C',
  kind: 'belt',
  contents: null,
  looseEnds: 1,
  curve: [
    {
      location: { x: 250800, y: -196900, z: 4200 },
      arriveTangent: { x: -1, y: 0, z: 0 },
      leaveTangent: { x: -250, y: 0, z: 0 },
    },
    {
      location: { x: 250550, y: -196900, z: 4800 },
      arriveTangent: { x: -250, y: 0, z: 0 },
      leaveTangent: { x: -1, y: 0, z: 0 },
    },
  ],
};

const query = (link: { query: Record<string, string> }) =>
  Object.fromEntries(new URLSearchParams(new URLSearchParams(link.query).toString()));

describe('the area See in 3D opens around a place', () => {
  it('reaches 30 m past the place on every side, in centimetres, at every height', () => {
    const link = linkTo({ snapshot: 's1', railDesignRisk: junction });

    expect(link?.query).toEqual({
      x0: '301720',
      y0: '-160640',
      x1: '307720',
      y1: '-154640',
      railDesign: junction.kind,
      at: junction.sitsAt,
    });
  });
});

describe('See in 3D for a rail design risk', () => {
  it("opens the snapshot's area around the risk's place", () => {
    const link = linkTo({ snapshot: 's1', railDesignRisk: junction });
    expect(link?.route).toEqual(['/snapshots', 's1', 'area']);
    expect(link?.query).toMatchObject({
      x0: '301720',
      y0: '-160640',
      x1: '307720',
      y1: '-154640',
    });
  });

  it('chooses the risk by its kind and where it sits, also once the link is reloaded', () => {
    const link = linkTo({ snapshot: 's1', railDesignRisk: junction });
    expect(choiceFrom(query(link!))).toEqual({
      tab: 'rail-design',
      kind: 'junctionGuardedByBlockSignals',
      sitsAt: 'block 7',
    });
  });

  it('offers no link for a risk with no place', () => {
    expect(linkTo({ snapshot: 's1', railDesignRisk: { ...junction, position: null } })).toBeNull();
  });
});

describe('See in 3D for a train risk', () => {
  it("opens the snapshot's area around the risk's place", () => {
    const link = linkTo({ snapshot: 's1', trainRisk: doesNotFit, train: 'ore' });
    expect(link?.route).toEqual(['/snapshots', 's1', 'area']);
    expect(link?.query).toMatchObject({
      x0: '278000',
      y0: '-176900',
      x1: '284000',
      y1: '-170900',
    });
  });

  it('chooses the risk under the train it was chosen for, also once the link is reloaded', () => {
    const link = linkTo({ snapshot: 's1', trainRisk: doesNotFit, train: 'ore' });
    expect(choiceFrom(query(link!))).toEqual({
      tab: 'trains',
      kind: 'doesNotFitAfterPathSignal',
      sitsAt: 'signal 3',
      chosen: 'ore',
    });
  });

  it('offers no link for a risk with no place', () => {
    expect(
      linkTo({ snapshot: 's1', trainRisk: { ...doesNotFit, position: null }, train: 'ore' }),
    ).toBeNull();
  });
});

describe('See in 3D for a vehicle path design risk', () => {
  it("opens the snapshot's area around the risk's place", () => {
    const link = linkTo({ snapshot: 's1', pathDesignRisk: roadEnd });
    expect(link?.route).toEqual(['/snapshots', 's1', 'area']);
    expect(link?.query).toMatchObject({
      x0: '217660',
      y0: '-181050',
      x1: '223660',
      y1: '-175050',
    });
  });

  it('chooses the risk by its kind and where it sits, also once the link is reloaded', () => {
    const link = linkTo({ snapshot: 's1', pathDesignRisk: roadEnd });
    expect(choiceFrom(query(link!))).toEqual({
      tab: 'path-design',
      kind: 'deadEnd',
      sitsAt: 'node 4',
    });
  });

  it('offers no link for a risk with no place', () => {
    expect(linkTo({ snapshot: 's1', pathDesignRisk: { ...roadEnd, position: null } })).toBeNull();
  });
});

describe('See in 3D for a vehicle risk', () => {
  const problem = { snapshot: 's1', vehicleRisk: unreachable, vehicle: 'id of f1' };

  it("opens the snapshot's area around the risk's place", () => {
    const link = linkTo(problem);
    expect(link?.route).toEqual(['/snapshots', 's1', 'area']);
    expect(link?.query).toMatchObject({
      x0: '222800',
      y0: '-195000',
      x1: '228800',
      y1: '-189000',
    });
  });

  it('chooses the risk under the vehicle it was chosen for, also once the link is reloaded', () => {
    expect(choiceFrom(query(linkTo(problem)!))).toEqual({
      tab: 'vehicles',
      kind: 'stationUnreachable',
      sitsAt: 'Ore in',
      chosen: 'id of f1',
    });
  });

  it('says which one it is among those of its kind at the same place, when it is not the first', () => {
    const link = linkTo({ ...problem, vehicleRisk: { ...unreachable, nth: 2 } });
    expect(choiceFrom(query(link!))).toEqual({
      tab: 'vehicles',
      kind: 'stationUnreachable',
      sitsAt: 'Ore in',
      nth: 2,
      chosen: 'id of f1',
    });
  });

  it.each(['0', '-1', '1.5', 'second'])('ignores nth=%s, which counts nothing', (nth) => {
    expect(choiceFrom({ ...linkTo(problem)!.query, nth })).not.toHaveProperty('nth');
  });

  it('offers no link for a risk with no place', () => {
    expect(linkTo({ ...problem, vehicleRisk: { ...unreachable, position: null } })).toBeNull();
  });
});

describe('See in 3D for a pipe design risk', () => {
  it("opens the snapshot's area around the risk's place", () => {
    const link = linkTo({ snapshot: 's2', pipeDesignRisk: pumpWithoutPower });
    expect(link?.route).toEqual(['/snapshots', 's2', 'area']);
    expect(link?.query).toMatchObject({
      x0: '-300450',
      y0: '-70520',
      x1: '-294450',
      y1: '-64520',
    });
  });

  it('chooses the risk by its kind and its piece, also once the link is reloaded', () => {
    const link = linkTo({ snapshot: 's2', pipeDesignRisk: pumpWithoutPower });
    expect(choiceFrom(query(link!))).toEqual({
      tab: 'pipe-design',
      kind: 'pumpWithoutPower',
      piece: 'Build_PipelinePump_C_1',
    });
  });
});

describe('See in 3D for a belt, lift or pipe', () => {
  it("opens the snapshot's area 30 m around the whole of it, at every height", () => {
    const link = linkTo({ snapshot: 's1', conveyor: looseBelt });
    expect(link?.route).toEqual(['/snapshots', 's1', 'area']);
    expect(link?.query).toMatchObject({
      x0: '247550',
      y0: '-199900',
      x1: '253800',
      y1: '-193900',
    });
    expect(link?.query).not.toHaveProperty('z0');
  });

  it('selects it, also once the link is reloaded', () => {
    const link = linkTo({ snapshot: 's1', conveyor: looseBelt });
    expect(choiceFrom(query(link!))).toEqual({ tab: 'info', piece: 'Build_ConveyorBeltMk6_C_1' });
  });

  it('offers no link for one with no curve', () => {
    expect(linkTo({ snapshot: 's1', conveyor: { ...looseBelt, curve: [] } })).toBeNull();
  });
});

describe('an area link without See in 3D', () => {
  it('chooses nothing', () => {
    expect(choiceFrom({ x0: '0', y0: '0', x1: '100', y1: '100' })).toBeNull();
  });

  it('chooses no train risk without its train', () => {
    expect(choiceFrom({ trainRisk: 'waitCycle', at: 'block 1' })).toBeNull();
  });

  it('chooses no pipe design risk without its piece', () => {
    expect(choiceFrom({ pipeDesign: 'pumpWithoutPower' })).toBeNull();
  });
});
