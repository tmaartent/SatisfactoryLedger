import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Api } from '../../api/api';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { vehicleChoice } from './vehicle-choice';

const vehicle = (id: string): VehicleResponse => ({
  id,
  type: 'truck',
  name: id,
  error: null,
  fuel: null,
  stops: [],
  legs: [],
  routeLengthMetres: null,
  roundTripSeconds: null,
  refuelsAt: [],
  risks: [],
  riskCount: 0,
});

const twoTrucks: VehiclesResponse = {
  holdsVehiclePaths: true,
  vehicles: [vehicle('coal truck'), vehicle('ore truck')],
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
};

async function choiceOfTwoTrucks(
  answer: () => Promise<{ status: number; body: VehiclesResponse }> = async () => ({
    status: 200,
    body: twoTrucks,
  }),
) {
  const api = { invoke$Response: answer };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const choice = TestBed.runInInjectionContext(() =>
    vehicleChoice({ snapshot: () => ({ id: 's1' }), stations: () => [], itemName: (item) => item }),
  );
  await TestBed.inject(ApplicationRef).whenStable();
  return choice;
}

describe('vehicleChoice: selecting a vehicle from outside the list', () => {
  it('chooses the vehicle as the list does', async () => {
    const choice = await choiceOfTwoTrucks();

    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
    expect(choice.details()?.name).toBe('ore truck');
  });

  it('keeps a vehicle chosen that is selected again', async () => {
    const choice = await choiceOfTwoTrucks();

    choice.select('ore truck');
    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
  });

  it('goes from the chosen vehicle to another one', async () => {
    const choice = await choiceOfTwoTrucks();
    choice.chosen.set('coal truck');

    choice.select('ore truck');

    expect(choice.chosen()).toBe('ore truck');
  });

  it('tells the list of every selection, also of the vehicle already chosen', async () => {
    const choice = await choiceOfTwoTrucks();
    expect(choice.selectedOutside()).toBeNull();

    choice.select('ore truck');
    const first = choice.selectedOutside();
    choice.select('ore truck');

    expect(first).toEqual({ vehicle: 'ore truck' });
    expect(choice.selectedOutside()).toEqual({ vehicle: 'ore truck' });
    expect(choice.selectedOutside()).not.toBe(first);
  });
});

describe('vehicleChoice: the vehicles whose route drives over a path', () => {
  const leg = (...paths: string[]) => ({ paths, lengthMetres: 10, problem: null });
  const onOneRoad: VehiclesResponse = {
    ...twoTrucks,
    vehicles: [
      { ...vehicle('coal truck'), legs: [leg('quarry', 'road'), leg('road')] },
      { ...vehicle('ore truck'), legs: [leg('mine')] },
      { ...vehicle('water'), name: '', type: 'fluidTruck', legs: [leg('lake'), leg('road')] },
    ],
  };
  const answering = (body: VehiclesResponse) => async () => ({ status: 200, body });

  it('names every vehicle of a path several routes drive once, with its type and the colour of the list', async () => {
    const choice = await choiceOfTwoTrucks(answering(onOneRoad));

    const listing = choice.listing();
    const colours = listing.state === 'ready' ? listing.vehicles.map(({ colour }) => colour) : [];
    expect(choice.vehiclesOver('road')).toMatchObject([
      { id: 'coal truck', name: 'coal truck', kind: 'Truck', colour: colours[0] },
      { id: 'water', name: 'Unnamed', kind: 'Fluid truck', colour: colours[2] },
    ]);
  });

  it('knows no vehicle for a path none drives', async () => {
    const choice = await choiceOfTwoTrucks(answering(onOneRoad));

    expect(choice.vehiclesOver('unused road')).toEqual([]);
  });

  it("doesn't know the vehicles while their answer is pending", () => {
    const api = { invoke$Response: () => new Promise(() => undefined) };
    TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
    const choice = TestBed.runInInjectionContext(() =>
      vehicleChoice({
        snapshot: () => ({ id: 's1' }),
        stations: () => [],
        itemName: (item) => item,
      }),
    );
    TestBed.tick();

    expect(choice.listing().state).toBe('pending');
    expect(choice.vehiclesOver('road')).toBeNull();
  });

  it("doesn't know the vehicles when their answer failed", async () => {
    const choice = await choiceOfTwoTrucks(async () => {
      throw new Error('no connection');
    });

    expect(choice.listing().state).toBe('failed');
    expect(choice.vehiclesOver('road')).toBeNull();
  });

  it("doesn't know the vehicles of a snapshot read without vehicle paths", async () => {
    const choice = await choiceOfTwoTrucks(
      answering({ ...onOneRoad, holdsVehiclePaths: false, vehicles: [] }),
    );

    expect(choice.vehiclesOver('road')).toBeNull();
  });
});
