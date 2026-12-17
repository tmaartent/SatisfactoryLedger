import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { areaAroundPlace, choiceFrom, linkTo } from './see-in-3d';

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

const query = (link: { query: Record<string, string> }) =>
  Object.fromEntries(new URLSearchParams(new URLSearchParams(link.query).toString()));

describe('the area See in 3D opens around a place', () => {
  it('reaches 30 m past the place on every side, in centimetres, at every height', () => {
    expect(areaAroundPlace({ x: 3047.2, y: -1576.4, z: 54.5 })).toEqual({
      x0: 301720,
      y0: -160640,
      x1: 307720,
      y1: -154640,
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
      train: 'ore',
    });
  });

  it('offers no link for a risk with no place', () => {
    expect(
      linkTo({ snapshot: 's1', trainRisk: { ...doesNotFit, position: null }, train: 'ore' }),
    ).toBeNull();
  });
});

describe('an area link without See in 3D', () => {
  it('chooses nothing', () => {
    expect(choiceFrom({ x0: '0', y0: '0', x1: '100', y1: '100' })).toBeNull();
  });

  it('chooses no train risk without its train', () => {
    expect(choiceFrom({ trainRisk: 'waitCycle', at: 'block 1' })).toBeNull();
  });
});
