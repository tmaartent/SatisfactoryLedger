import { MapRails } from '../../api/models/map-rails';
import { MapTrack } from '../../api/models/map-track';
import { TrackPosition } from '../../api/models/track-position';
import { Area } from './area-model';
import { railsInArea } from './rails-in-area';

const track = (id: string, from: number, to: number): MapTrack => ({
  id,
  railNetwork: 0,
  unused: false,
  lengthMetres: Math.abs(to - from),
  curve: [from, to].map((x) => ({
    location: { x, y: 0, z: 0 },
    arriveTangent: { x: to - from, y: 0, z: 0 },
    leaveTangent: { x: to - from, y: 0, z: 0 },
  })),
});

const at = (x: number): TrackPosition => ({ x, y: 0, z: 0 });

const anArea: Area = { x0: 0, y0: -1000, x1: 10000, y1: 1000 };

const rails: MapRails = {
  tracks: [track('across-the-edge', 50, 200), track('inside', 10, 90), track('outside', 150, 300)],
  signals: [
    { id: 'in', kind: 'block', at: at(50), towards: at(1), twoWay: false },
    { id: 'out', kind: 'path', at: at(150), towards: at(1), twoWay: false },
  ],
  bufferStops: [
    { id: 'in', track: 'inside', at: at(10), towards: at(-1) },
    { id: 'out', track: 'outside', at: at(300), towards: at(1) },
  ],
  stations: [
    { id: 'starts-inside', name: 'A', from: at(80), to: at(120), platforms: [], building: null },
    { id: 'ends-inside', name: 'B', from: at(-20), to: at(20), platforms: [], building: null },
    { id: 'outside', name: 'C', from: at(200), to: at(240), platforms: [], building: null },
    {
      id: 'platforms-reach-in',
      name: 'D',
      from: at(-60),
      to: at(-40),
      building: null,
      platforms: [
        {
          id: 'empty',
          kind: 'empty',
          from: at(-40),
          to: at(20),
          turnedRound: false,
          building: null,
        },
      ],
    },
  ],
};

describe('the rails lying in an area, by the belts’ edge rule', () => {
  it('holds the tracks with any point inside the area, whole', () => {
    const tracks = railsInArea(rails, anArea).tracks;
    expect(tracks.map((t) => t.id)).toEqual(['across-the-edge', 'inside']);
    expect(tracks[0]).toBe(rails.tracks[0]);
  });

  it('holds the signals and buffer stops standing inside the area', () => {
    const inArea = railsInArea(rails, anArea);
    expect(inArea.signals.map((s) => s.id)).toEqual(['in']);
    expect(inArea.bufferStops.map((s) => s.id)).toEqual(['in']);
  });

  it('holds the train stations with any point of them or their platforms inside the area, whole', () => {
    expect(railsInArea(rails, anArea).stations.map((s) => s.id)).toEqual([
      'starts-inside',
      'ends-inside',
      'platforms-reach-in',
    ]);
  });

  it('reads the rails in metres against an area in centimetres, at every height', () => {
    const high = { ...rails, signals: [{ ...rails.signals[0], at: { x: 50, y: 0, z: 500 } }] };
    expect(railsInArea(high, anArea).signals).toHaveLength(1);
    expect(railsInArea(high, { ...anArea, z0: 0, z1: 1000 }).signals).toHaveLength(0);
  });
});
