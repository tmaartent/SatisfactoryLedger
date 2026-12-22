import { MapTruckStation } from '../../api/models/map-truck-station';
import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { pathLooks } from './path-looks';

const path = (id: string, marks: Partial<MapVehiclePath> = {}): MapVehiclePath => ({
  id,
  type: 'universal',
  vehiclePathNetwork: 0,
  unused: false,
  legacy: false,
  condition: 'connected',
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
  it.each([
    ['connected at both ends blue', 'connected', '#2f9bff'],
    ['intersecting another green', 'intersecting', '#4cd964'],
    ['with a loose end yellow', 'looseEnd', '#ffd60a'],
    ['that is invalid red', 'invalid', '#ff3b30'],
  ] as const)('draws a vehicle path %s, solid, as the game does', (_, condition, colour) => {
    const looks = pathLooks([path('road', { condition })]);

    expect(looks.of('road')).toEqual({ colour, dashes: null, kind: condition, unused: false });
  });

  it('draws a legacy path dashed purple, whatever its condition', () => {
    const looks = pathLooks([path('old', { legacy: true, condition: 'looseEnd' })]);

    expect(looks.of('old')).toEqual({
      colour: '#9575cd',
      dashes: '6 4',
      kind: 'legacy',
      unused: false,
    });
  });

  it('draws a path of an unused vehicle path network dashed, in its faded colour', () => {
    const looks = pathLooks([
      path('half-built', { unused: true }),
      path('quiet crossing', { unused: true, condition: 'intersecting' }),
    ]);

    expect(looks.of('half-built')).toEqual({
      colour: '#2b5a85',
      dashes: '4 4',
      kind: 'connected',
      unused: true,
    });
    expect(looks.of('quiet crossing').colour).toBe('#35733f');
  });

  it('names only the looks the snapshot holds in the legend, in a fixed order', () => {
    const looks = pathLooks([
      path('half-built', { unused: true, vehiclePathNetwork: 1 }),
      path('steep', { condition: 'invalid' }),
      path('stub', { condition: 'looseEnd' }),
      path('crossing', { condition: 'intersecting' }),
    ]);

    expect(looks.keys.map((key) => key.text)).toEqual([
      'Vehicle path connected at both ends',
      'Intersecting vehicle path',
      'Vehicle path with a loose end',
      "Invalid vehicle path (not every vehicle it's meant for can drive it)",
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
