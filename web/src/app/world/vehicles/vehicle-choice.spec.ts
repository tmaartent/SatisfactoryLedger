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

async function choiceOfTwoTrucks() {
  const api = { invoke$Response: async () => ({ status: 200, body: twoTrucks }) };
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
