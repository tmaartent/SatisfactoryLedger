import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { blockColour } from './rail-layer';
import { routeWindow } from './route-window';

const track = (id: string, block: number, lengthMetres = 10, pathBlock = false): TrackResponse => ({
  id,
  block,
  blockColour: block % 3,
  pathBlock,
  lengthMetres,
  railNetwork: 0,
  curve: [],
});

const stop = (name: string) => ({ station: name, name });

const along = (...legs: string[][]): TrainResponse => ({
  id: 'train',
  name: 'Train',
  length: 16,
  twoHeaded: false,
  vehicles: [],
  stops: [],
  legs: legs.map((tracks) => ({ from: stop('a'), to: stop('b'), tracks, blocks: [] })),
  unpredictableLegs: [],
  risks: [],
  riskCount: 0,
  afterPathBlocks: [],
  inPassingLanes: [],
});

const aLine = (blocks: number): TrackResponse[] =>
  Array.from({ length: blocks }, (_, i) => track(`t${i}`, i));

const theLine = (blocks: number) => [aLine(blocks).map((t) => t.id)];

describe('routeWindow, the window of 11 blocks on a train route', () => {
  it('opens at the start of the route, showing its first 11 blocks of all of them', () => {
    const window = routeWindow(along(...theLine(30)), aLine(30), null)!;

    expect(window.parts.map((part) => part.number)).toEqual([1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]);
    expect([window.first, window.last, window.total]).toEqual([1, 11, 30]);
    expect(window.centredOn).toBe('the start of the route');
    expect(window.parts[0].focus).toBe(true);
  });

  it('merges consecutive tracks of one block into one part, as long as they are together', () => {
    const tracks = [track('a', 7, 20, true), track('b', 7, 15, true), track('c', 4, 40)];

    const window = routeWindow(along(['a', 'b', 'c']), tracks, null)!;

    expect(window.parts).toEqual([
      {
        number: 1,
        block: 7,
        colour: blockColour(1),
        pathBlock: true,
        lengthMetres: 35,
        focus: true,
        tracks: ['a', 'b'],
      },
      {
        number: 2,
        block: 4,
        colour: blockColour(1),
        pathBlock: false,
        lengthMetres: 40,
        focus: false,
        tracks: ['c'],
      },
    ]);
  });

  it('runs on from one leg into the next, the train station track they share counted once', () => {
    const tracks = [track('a', 0), track('station', 1, 30), track('c', 2)];

    const window = routeWindow(along(['a', 'station'], ['station', 'c']), tracks, null)!;

    expect(window.parts.map((part) => [part.block, part.lengthMetres])).toEqual([
      [0, 10],
      [1, 30],
      [2, 10],
    ]);
  });

  it('counts a block once per visit', () => {
    const tracks = [track('a', 0), track('b', 1)];

    const window = routeWindow(along(['a', 'b', 'a']), tracks, null)!;

    expect(window.parts.map((part) => part.block)).toEqual([0, 1, 0]);
  });

  it('centres on the block of the track clicked, naming it', () => {
    const window = routeWindow(along(...theLine(30)), aLine(30), {
      track: 't14',
      why: 'clicked on the map',
    })!;

    expect([window.first, window.last]).toEqual([10, 20]);
    expect(window.parts.find((part) => part.focus)?.number).toBe(15);
    expect(window.centredOn).toBe('block 15, clicked on the map');
  });

  it('stays full near the end of the route', () => {
    const window = routeWindow(along(...theLine(30)), aLine(30), { track: 't28', why: 'x' })!;

    expect([window.first, window.last]).toEqual([20, 30]);
    expect(window.parts.find((part) => part.focus)?.number).toBe(29);
  });

  it('stays full near the start of the route', () => {
    const window = routeWindow(along(...theLine(30)), aLine(30), { track: 't2', why: 'x' })!;

    expect([window.first, window.last]).toEqual([1, 11]);
    expect(window.parts.find((part) => part.focus)?.number).toBe(3);
  });

  it('shows the whole of a route shorter than the window', () => {
    const window = routeWindow(along(...theLine(4)), aLine(4), { track: 't3', why: 'x' })!;

    expect([window.first, window.last, window.total]).toEqual([1, 4, 4]);
  });

  it('centres on the first visit to a block the route passes more than once', () => {
    const tracks = aLine(20);
    const there = tracks.map((t) => t.id);

    const window = routeWindow(along(there, [...there].reverse()), tracks, {
      track: 't19',
      why: 'x',
    })!;

    expect(window.total).toBe(39);
    expect(window.parts.find((part) => part.focus)?.number).toBe(20);
  });

  it('centres on the visit to a block the route passes twice that lies nearest where the window was centred', () => {
    const tracks = aLine(20);
    const there = tracks.map((t) => t.id);
    const route = along(there, [...there].reverse());

    const nearTheEnd = routeWindow(route, tracks, { track: 't5', why: 'x' }, 30)!;
    const nearTheStart = routeWindow(route, tracks, { track: 't5', why: 'x' }, 2)!;

    expect(nearTheEnd.parts.find((part) => part.focus)?.number).toBe(34);
    expect(nearTheEnd.centredOn).toBe('block 34, x');
    expect(nearTheEnd.centre).toBe(33);
    expect(nearTheStart.parts.find((part) => part.focus)?.number).toBe(6);
  });

  it('stays at the start when the track focused on is not on the route', () => {
    const window = routeWindow(along(...theLine(30)), aLine(30), { track: 'elsewhere', why: 'x' })!;

    expect(window.first).toBe(1);
    expect(window.centredOn).toBe('the start of the route');
  });

  it('has no window for a train without a predicted leg', () => {
    expect(routeWindow(along(), aLine(3), null)).toBeNull();
  });
});
