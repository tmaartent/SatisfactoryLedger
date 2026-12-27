import { MapHeadLift } from '../api/models/map-head-lift';
import {
  buildingColour,
  conveyorColours,
  conveyorLook,
  providerEdgeOnTheMap,
} from './piece-colour';

const belt = { kind: 'belt' as const, looseEnds: 0, headLift: null };
const pipe = (status: MapHeadLift['status']) => ({
  kind: 'pipe' as const,
  looseEnds: 0,
  headLift: { status, metres: 2 },
});

describe('the colour of a belt, lift or pipe (BR-A12, BR-A22)', () => {
  const colour = (...asked: Parameters<typeof conveyorLook>) =>
    conveyorColours[conveyorLook(...asked)];

  it("is its kind's, when nothing is wrong with it", () => {
    expect([colour(belt, false), colour({ ...belt, kind: 'pipe' }, false)]).toEqual([
      '#90a4ae',
      '#4dd0e1',
    ]);
  });

  it('is red for a bottleneck', () => {
    expect(colour(belt, true)).toBe('#ef5350');
  });

  it('is red for one with an end connected to nothing (asked 2026-11-23)', () => {
    expect(colour({ ...belt, looseEnds: 1 }, false)).toBe('#ef5350');
  });

  it('is orange for a pipe short of head lift (BR-A22)', () => {
    expect(colour(pipe('shortOfHeadLift'), false)).toBe('#ffa726');
  });

  it('is red for a pipe with a loose end that is also short of head lift', () => {
    expect(colour({ ...pipe('shortOfHeadLift'), looseEnds: 1 }, false)).toBe('#ef5350');
  });

  it("is a pipe's for a pipe near the limit, which its design risk marks", () => {
    expect(colour(pipe('nearTheLimit'), false)).toBe('#4dd0e1');
  });

  it("is a pipe's for a pipe within head lift", () => {
    expect(colour(pipe('withinHeadLift'), false)).toBe('#4dd0e1');
  });
});

describe('the colour of a building', () => {
  it("is its status's for a machine, grey-blue while it is not analysed", () => {
    expect([
      buildingColour('machine', 'starved', 'map'),
      buildingColour('machine', undefined, 'map'),
    ]).toEqual(['#ef5350', '#78909c']);
  });

  it("is purple for a consumer, and its status's for a generator (BR-W8)", () => {
    expect([
      buildingColour('consumer', undefined, 'map'),
      buildingColour('consumer', 'outputBlocked', 'map'),
    ]).toEqual(['#ab47bc', '#ffa726']);
  });

  it('is grey-blue for a splitter, lift or storage', () => {
    expect(buildingColour('logistics', undefined, 'map')).toBe('#78909c');
  });

  it('is blue for a provider on the map and grey-blue in 3D', () => {
    expect([
      buildingColour('provider', undefined, 'map'),
      buildingColour('provider', undefined, '3d'),
    ]).toEqual(['#42a5f5', '#78909c']);
  });

  it("edges a provider on the map in its node's purity, or in blue without a node", () => {
    expect([providerEdgeOnTheMap('pure'), providerEdgeOnTheMap(null)]).toEqual([
      '#43a047',
      '#42a5f5',
    ]);
  });
});
