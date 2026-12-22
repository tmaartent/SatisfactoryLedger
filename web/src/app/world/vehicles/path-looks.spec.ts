import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { pathLooks } from './path-looks';

const path = (id: string, marks: Partial<MapVehiclePath> = {}): MapVehiclePath => ({
  id,
  type: 'universal',
  vehiclePathNetwork: 0,
  unused: false,
  legacy: false,
  intersection: false,
  verdicts: [],
  curve: [],
  ...marks,
});

describe('pathLooks: how each vehicle path of the map looks', () => {
  it('draws a vehicle path in the one neutral colour, solid, showing the way it runs', () => {
    const looks = pathLooks([path('road')]);

    expect(looks.of('road')).toEqual({
      colour: '#d7ccc8',
      dashes: null,
      hatched: false,
      showsWay: true,
      kind: 'path',
    });
  });

  it('hatches a vehicle path in an intersection', () => {
    const looks = pathLooks([path('crossing', { intersection: true })]);

    expect(looks.of('crossing').hatched).toBe(true);
    expect(looks.of('crossing').colour).toBe('#d7ccc8');
  });

  it('draws a legacy path dashed purple', () => {
    const looks = pathLooks([path('old', { legacy: true })]);

    expect(looks.of('old')).toEqual({
      colour: '#9575cd',
      dashes: '6 4',
      hatched: false,
      showsWay: true,
      kind: 'legacy',
    });
  });

  it('draws a path of an unused vehicle path network dashed and muted', () => {
    const looks = pathLooks([path('half-built', { unused: true, vehiclePathNetwork: 1 })]);

    expect(looks.of('half-built')).toEqual({
      colour: '#6d6560',
      dashes: '4 4',
      hatched: false,
      showsWay: true,
      kind: 'unused',
    });
  });

  it('keeps the hatching of an intersection on an unused network', () => {
    const looks = pathLooks([path('quiet crossing', { unused: true, intersection: true })]);

    expect(looks.of('quiet crossing').hatched).toBe(true);
  });

  it('names only the looks the snapshot holds in the legend, in a fixed order', () => {
    const looks = pathLooks([
      path('half-built', { unused: true, vehiclePathNetwork: 1 }),
      path('road'),
      path('crossing', { intersection: true }),
    ]);

    expect(looks.keys.map((key) => key.text)).toEqual([
      'Vehicle path, with the way it runs',
      'Intersection (hatched)',
      'Path on an unused vehicle path network (no vehicle stops on it)',
    ]);
  });

  it('counts the paths and networks in the legend line', () => {
    const looks = pathLooks([
      path('a'),
      path('b'),
      path('c', { unused: true, vehiclePathNetwork: 1 }),
    ]);

    expect(looks.legend).toBe('3 vehicle paths in 2 vehicle path networks, 1 unused');
  });

  it('says which vehicle path network a path is on, and whether it is unused', () => {
    const looks = pathLooks([path('a'), path('c', { unused: true, vehiclePathNetwork: 1 })]);

    expect(looks.network('a')).toBe('Vehicle path network 1 of 2');
    expect(looks.network('c')).toBe('Vehicle path network 2 of 2, unused: no vehicle stops on it');
  });
});
