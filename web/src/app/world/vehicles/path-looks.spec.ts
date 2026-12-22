import { MapTruckStation } from '../../api/models/map-truck-station';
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

const station = (id: string, marks: Partial<MapTruckStation> = {}): MapTruckStation => ({
  id,
  name: id,
  place: { x: 0, y: 0, z: 0 },
  unloads: false,
  fluid: false,
  vehiclePathNetwork: 0,
  unused: false,
  refuelling: 'noVehicleRefuels',
  fuelPerMinute: null,
  fuel: null,
  vehicles: [],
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

  it('marks a truck station L when it loads and U when it unloads, solid in brown and fluid in blue', () => {
    const looks = pathLooks(
      [path('road')],
      [station('ore in'), station('water out', { unloads: true, fluid: true })],
    );

    expect(looks.station('ore in')).toEqual({
      letter: 'L',
      colour: '#8d6e63',
      form: 'solid',
      refuels: false,
    });
    expect(looks.station('water out')).toEqual({
      letter: 'U',
      colour: '#4fc3f7',
      form: 'fluid',
      refuels: false,
    });
  });

  it('gives a truck station where a vehicle refuels the fuel mark, and the legend its key', () => {
    const looks = pathLooks(
      [path('road')],
      [
        station('fuel stop', { refuelling: 'known', fuelPerMinute: 1 }),
        station('not known', { refuelling: 'notKnown' }),
      ],
    );

    expect([looks.station('fuel stop').refuels, looks.station('not known').refuels]).toEqual([
      true,
      false,
    ]);
    expect(looks.stationKeys.map((key) => key.text)).toEqual([
      'Truck station: L loads, U unloads',
      'Fuel mark: a vehicle refuels here',
    ]);
  });

  it('names the truck station forms the snapshot holds in the legend', () => {
    const looks = pathLooks([path('road')], [station('ore in')]);

    expect(looks.stationKeys).toEqual([
      { text: 'Truck station: L loads, U unloads', colour: '#8d6e63', fuelMark: false },
    ]);
  });

  it('counts the truck stations, and a network of a station alone, in the legend line', () => {
    const looks = pathLooks(
      [path('a'), path('b')],
      [station('on the road'), station('built before', { vehiclePathNetwork: 1, unused: true })],
    );

    expect(looks.legend).toBe(
      '2 vehicle paths and 2 truck stations in 2 vehicle path networks, 1 unused',
    );
  });

  it('says which vehicle path network a truck station is on', () => {
    const looks = pathLooks(
      [path('a')],
      [station('built before', { vehiclePathNetwork: 1, unused: true })],
    );

    expect(looks.network('built before')).toBe(
      'Vehicle path network 2 of 2, unused: no vehicle stops on it',
    );
  });
});
