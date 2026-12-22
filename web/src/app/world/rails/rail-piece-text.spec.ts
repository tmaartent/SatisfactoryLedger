import { MapTrack } from '../../api/models/map-track';
import { TooltipText } from '../marks-on-the-map';
import { railPieceText } from './rail-piece-text';
import { trackLooks } from './track-looks';

const track = (id: string, lengthMetres: number): MapTrack => ({
  id,
  railNetwork: 0,
  unused: false,
  lengthMetres,
  curve: [],
});

const origin = { x: 0, y: 0, z: 0 };
const main = track('main', 120.4);
const looksInBlocks = trackLooks([main], {
  state: 'ready',
  tracks: [{ id: 'main', block: 2, blockColour: 0, pathBlock: false }],
});
const facts = { tracks: [main], looks: looksInBlocks, signalErrors: new Map() };

describe('the description of a rail piece', () => {
  it('is, for a track, its length, its block and its network', () => {
    expect(railPieceText({ kind: 'track', track: main }, facts)).toEqual<TooltipText>({
      title: 'Track',
      status: null,
      lines: ['120 m long', 'Block 3', looksInBlocks.network('main').text],
    });
  });

  it('is, for a track in no block, that it is in no block', () => {
    const looks = trackLooks([main], { state: 'ready', tracks: [] });

    expect(railPieceText({ kind: 'track', track: main }, { ...facts, looks }).lines[1]).toBe(
      'In no block',
    );
  });

  it('is, for a buffer stop, the length, block and network of the track it closes', () => {
    const stop = { id: 'stop', track: 'main', at: origin, towards: origin };

    expect(railPieceText({ kind: 'bufferStop', stop }, facts)).toEqual<TooltipText>({
      title: 'Buffer stop',
      status: null,
      lines: ['Closes the end of a 120 m track', 'Block 3', looksInBlocks.network('main').text],
    });
  });

  describe('for a signal', () => {
    const signal = {
      id: 'east',
      kind: 'block' as const,
      at: origin,
      towards: origin,
      twoWay: false,
    };

    it('is its name alone when it has no signal error', () => {
      expect(railPieceText({ kind: 'signal', signal }, facts)).toEqual<TooltipText>({
        title: 'Block signal',
        status: null,
        lines: [],
      });
    });

    it('names each signal error it is part of, the first as its status, and says when it is one of a two-way pair', () => {
      const signalErrors = new Map([['east', ['No exit signal', 'Signal loops into itself']]]);
      const pair = { ...signal, kind: 'path' as const, twoWay: true };

      expect(
        railPieceText({ kind: 'signal', signal: pair }, { ...facts, signalErrors }),
      ).toEqual<TooltipText>({
        title: 'Path signal',
        status: 'No exit signal: see Rail design',
        lines: ['One of a two-way pair', 'Signal loops into itself: see Rail design'],
      });
    });
  });

  describe('for a train station and its platforms', () => {
    const platform = (id: string, kind: 'freight' | 'fluid' | 'empty', turnedRound = false) => ({
      id,
      kind,
      turnedRound,
      from: origin,
      to: origin,
      building: null,
    });
    const station = {
      id: 'coal',
      name: 'Coal Mine',
      from: origin,
      to: origin,
      building: null,
      platforms: [platform('first', 'freight'), platform('second', 'empty', true)],
    };

    it('is, for the station, its name and the platforms in their row', () => {
      expect(railPieceText({ kind: 'station', station }, facts)).toEqual<TooltipText>({
        title: 'Train station',
        status: null,
        lines: ['Coal Mine', 'Platforms in their row: freight, empty'],
      });
    });

    it('is, for a station with no platforms, that it has none', () => {
      const bare = { ...station, platforms: [] };

      expect(railPieceText({ kind: 'station', station: bare }, facts).lines).toEqual([
        'Coal Mine',
        'No platforms',
      ]);
    });

    it('is, for a platform, its kind, its place in the row and its station', () => {
      const first = station.platforms[0];

      expect(
        railPieceText({ kind: 'platform', station, platform: first }, facts),
      ).toEqual<TooltipText>({
        title: 'Freight platform 1 of 2 of Coal Mine',
        status: null,
        lines: ['Platforms in their row: freight, empty'],
      });
    });

    it('says when a platform is built turned round', () => {
      const second = station.platforms[1];

      expect(
        railPieceText({ kind: 'platform', station, platform: second }, facts),
      ).toEqual<TooltipText>({
        title: 'Empty platform 2 of 2 of Coal Mine',
        status: null,
        lines: [
          'Built turned round, facing the other way to its station',
          'Platforms in their row: freight, empty',
        ],
      });
    });
  });

  it('is, for a switch, how many tracks it leads to', () => {
    const junction = { at: origin, tracks: 3 };

    expect(railPieceText({ kind: 'switch', junction }, facts)).toEqual<TooltipText>({
      title: 'Switch',
      status: null,
      lines: ['Leads to 3 tracks'],
    });
  });
});
