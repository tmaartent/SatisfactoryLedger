import { MapTrack } from '../../api/models/map-track';
import { TrackResponse } from '../../api/models/track-response';
import { trackLooks } from './track-looks';

const shape = (id: string, unused = false): MapTrack => ({
  id,
  railNetwork: unused ? 1 : 0,
  unused,
  lengthMetres: 10,
  curve: [],
});

const block = (id: string, number: number, colour: number, pathBlock = false): TrackResponse => ({
  id,
  block: number,
  blockColour: colour,
  pathBlock,
});

describe('trackLooks: how each track of the map looks while its blocks are worked out', () => {
  it('draws every track in the neutral rail colour while the blocks are being worked out', () => {
    const looks = trackLooks([shape('main'), shape('side')], { state: 'pending' });

    expect(looks.of('main')).toEqual({ colour: '#9e9e9e', block: null, pathBlock: false });
    expect(looks.of('side')).toEqual(looks.of('main'));
    expect(looks.legend).toBe('Blocks: being worked out');
  });

  it('colours each track by its block once the blocks are in', () => {
    const looks = trackLooks([shape('main'), shape('side')], {
      state: 'ready',
      tracks: [block('main', 0, 0), block('side', 1, 2, true)],
    });

    expect(looks.of('main')).toEqual({ colour: '#42a5f5', block: 0, pathBlock: false });
    expect(looks.of('side')).toEqual({ colour: '#ffa726', block: 1, pathBlock: true });
    expect(looks.legend).toBeNull();
  });

  it('mutes a track on an unused rail network, before and after the blocks are in, keeping its path-block mark', () => {
    const unused = shape('abandoned', true);
    const blocks = { state: 'ready' as const, tracks: [block('abandoned', 3, 1, true)] };

    expect(trackLooks([unused], { state: 'pending' }).of('abandoned').colour).toBe('#555b60');
    expect(trackLooks([unused], blocks).of('abandoned')).toEqual({
      colour: '#555b60',
      block: 3,
      pathBlock: true,
    });
  });

  it('keeps the tracks neutral with the reason when working out the rails failed', () => {
    const looks = trackLooks([shape('main')], {
      state: 'failed',
      reason: 'A track bent backwards',
    });

    expect(looks.of('main')).toEqual({ colour: '#9e9e9e', block: null, pathBlock: false });
    expect(looks.legend).toBe('Blocks: not worked out, A track bent backwards');
  });
});

describe("trackLooks: a track's rail network", () => {
  const on = (id: string, railNetwork: number, unused = false): MapTrack => ({
    ...shape(id, unused),
    railNetwork,
  });
  const looks = trackLooks([on('main', 0), on('branch', 1), on('abandoned', 2, true)], {
    state: 'pending',
  });

  it('names its network among all the networks, and says when no train stops on it', () => {
    expect(looks.network('main').text).toBe('Rail network 1 of 3');
    expect(looks.network('abandoned').text).toBe(
      'Rail network 3 of 3, unused: no train stops on it',
    );
  });

  it('tells a track off the largest rail network', () => {
    expect(looks.network('main').offLargest).toBe(false);
    expect(looks.network('branch').offLargest).toBe(true);
  });
});
