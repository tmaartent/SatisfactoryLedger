import { MapTruckStation } from '../../api/models/map-truck-station';
import { TruckStationFinding } from '../../api/models/truck-station-finding';
import { stationFuel } from './vehicle-path-facts';

const itemName = (item: string) => (item === 'Desc_Coal_C' ? 'Coal' : item);

const station = (looks: Partial<MapTruckStation> = {}): MapTruckStation => ({
  id: 'station-1',
  name: 'Coal stop',
  cargo: [],
  fluid: false,
  unloads: false,
  fuel: 'Desc_Coal_C',
  fuelInSlot: ['Desc_Coal_C'],
  fuelPerMinute: 2,
  holds: null,
  place: { x: 0, y: 0, z: 0 },
  refuelling: 'known',
  unused: false,
  vehiclePathNetwork: 0,
  vehicles: [],
  ...looks,
});

const finding = (looks: Partial<TruckStationFinding> = {}): TruckStationFinding => ({
  id: 'station-1',
  className: 'Build_TruckStation_C',
  fuel: 'Desc_Coal_C',
  approximate: false,
  burns: 2,
  supplied: 1.5,
  noVehicleRefuels: false,
  position: null,
  ...looks,
});

describe("a truck station's fuel (BR-A28)", () => {
  it("says the save's record before the analysis is worked out", () => {
    expect(stationFuel(station(), undefined, itemName)).toBe('Hands out 2 Coal a minute');
  });

  it('says what its vehicles burn and what it gets in the model, once the analysis is worked out', () => {
    expect(stationFuel(station(), finding(), itemName)).toBe('Vehicles burn Coal 2/min · gets 1.5');
  });

  it('says no vehicle refuels here and its fuel burns nothing, when the analysis finds so', () => {
    expect(
      stationFuel(
        station({ refuelling: 'noVehicleRefuels' }),
        finding({ noVehicleRefuels: true, burns: null, supplied: 0 }),
        itemName,
      ),
    ).toBe('No vehicle refuels here: its Coal burns nothing');
  });

  it("says no vehicle refuels here from the save's record before the analysis", () => {
    expect(stationFuel(station({ refuelling: 'noVehicleRefuels' }), undefined, itemName)).toBe(
      'No vehicle refuels here',
    );
  });
});
