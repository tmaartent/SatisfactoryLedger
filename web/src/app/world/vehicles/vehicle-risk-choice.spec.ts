import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Api } from '../../api/api';
import { getVehicles } from '../../api/fn/world/get-vehicles';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { VehiclesResponse } from '../../api/models/vehicles-response';
import { choiceFrom } from '../area/see-in-3d';
import { AreaOfTheChoice } from './vehicle-choice';
import { vehicleRiskChoice } from './vehicle-risk-choice';

const deadEnd: VehiclePathDesignRiskResponse = {
  kind: 'deadEnd',
  numbers: [],
  paths: ['spur', 'bend'],
  position: { x: 10, y: 20, z: 0 },
  sitsAt: 'spur',
  station: null,
  unused: false,
  way: null,
  nearestStation: null,
};

const farAway: VehiclePathDesignRiskResponse = {
  ...deadEnd,
  paths: ['far'],
  position: { x: 9000, y: 9000, z: 0 },
  sitsAt: 'far',
};

const noFuel: VehicleRiskResponse = {
  docking: [],
  fluidStation: null,
  from: null,
  fuelStop: null,
  heldUp: [],
  kind: 'noFuelOnTheRoute',
  numbers: [],
  position: { x: 30, y: 40, z: 0 },
  routeStops: [],
  sitsAt: 'depot',
  stop: null,
  vehicles: ['truck'],
  waits: [],
};

const truck: VehicleResponse = {
  id: 'truck',
  type: 'truck',
  name: 'truck',
  error: null,
  fuel: null,
  stops: [],
  legs: [],
  routeLengthMetres: null,
  roundTripSeconds: null,
  refuelsAt: [],
  risks: [noFuel],
  riskCount: 1,
};

const fleet: VehiclesResponse = {
  holdsVehiclePaths: true,
  vehicles: [truck],
  vehicleRiskKinds: [],
  vehicleRisksNotCheckedBecause: null,
  flowAnalysisPending: false,
};

const pathDesign: VehiclePathDesignRisksResponse = {
  risks: [deadEnd, farAway],
  kinds: [],
  notCheckedBecause: null,
};

async function chosen(
  tab: string | undefined,
  area?: AreaOfTheChoice,
  vehicles: VehicleResponse[] = [truck],
) {
  const api = {
    invoke$Response: async (fn: unknown) => ({
      status: 200,
      body: fn === getVehicles ? { ...fleet, vehicles } : pathDesign,
    }),
  };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const openTab = signal(tab);
  const risks = TestBed.runInInjectionContext(() =>
    vehicleRiskChoice({
      snapshot: () => ({ id: 's1' }),
      shapes: () => undefined,
      itemName: (item) => item,
      openTab,
      area,
    }),
  );
  await TestBed.inject(ApplicationRef).whenStable();
  return { risks, openTab };
}

describe('the vehicle risk choice, one for the map and the 3D view (BR-A29)', () => {
  it('lights the picked path design risk along its paths while the Path design tab is open', async () => {
    const { risks } = await chosen('path-design');
    risks.design.picked.set(deadEnd);

    expect(risks.lit()).toEqual({
      tab: 'path-design',
      risk: deadEnd,
      place: { paths: ['spur', 'bend'], position: deadEnd.position },
    });
  });

  it("lights the picked vehicle risk at its place while the Vehicles tab is open, on none of the vehicle's paths", async () => {
    const { risks } = await chosen('vehicles');
    risks.choice.chosen.set('truck');
    risks.choice.pickedRisk.set(noFuel);

    expect(risks.lit()).toEqual({
      tab: 'vehicles',
      risk: noFuel,
      place: { paths: [], position: noFuel.position },
    });
  });

  it('lights nothing while another tab is open, and draws the design risks only behind their tab', async () => {
    const { risks, openTab } = await chosen('path-design');
    risks.design.picked.set(deadEnd);
    expect(risks.drawn()).toEqual([deadEnd, farAway]);

    openTab.set('trains');
    expect(risks.lit()).toBeNull();
    expect(risks.drawn()).toEqual([]);
  });

  it('picks the risk a link names in the choice of the tab it names', async () => {
    const { risks } = await chosen(undefined);

    risks.choose({ tab: 'vehicles', kind: 'noFuelOnTheRoute', sitsAt: 'depot', chosen: 'truck' });
    risks.choose({ tab: 'path-design', kind: 'deadEnd', sitsAt: 'spur' });
    TestBed.tick();

    expect(risks.choice.chosen()).toBe('truck');
    expect(risks.choice.pickedRisk()).toBe(noFuel);
    expect(risks.design.picked()).toBe(deadEnd);
  });

  describe('two risks of one vehicle alike but for where they come from', () => {
    const fromWater = {
      ...noFuel,
      from: { node: 'node of Water in', station: 'Water in', name: 'Water in', fluid: false },
    };
    const fromCoal = {
      ...noFuel,
      from: { node: 'node of Coal in', station: 'Coal in', name: 'Coal in', fluid: false },
    };
    const twice = { ...truck, risks: [fromWater, fromCoal], riskCount: 2 };

    it.each([
      { which: 'the first', risk: fromWater },
      { which: 'the second', risk: fromCoal },
    ])('opens $which in 3D when that is the picked one', async ({ risk }) => {
      const { risks } = await chosen(undefined, undefined, [twice]);
      risks.choice.chosen.set('truck');
      risks.choice.pickedRisk.set(risk);
      const requested = choiceFrom(risks.choice.riskIn3d()!.query);
      risks.choice.chosen.set(null);

      if (requested?.tab === 'vehicles') risks.choose(requested);
      TestBed.tick();

      expect(risks.choice.pickedRisk()).toBe(risk);
    });

    it('opens the first for a link that does not say which', async () => {
      const { risks } = await chosen(undefined, undefined, [twice]);
      risks.choose({ tab: 'vehicles', kind: noFuel.kind, sitsAt: noFuel.sitsAt, chosen: 'truck' });
      TestBed.tick();

      expect(risks.choice.pickedRisk()).toBe(fromWater);
    });
  });

  it('lists only the design risks that stand in its area', async () => {
    const { risks } = await chosen('path-design', {
      lists: () => true,
      holds: ({ x }) => x < 100,
    });

    expect(risks.design.report()?.risks).toEqual([deadEnd]);
  });
});
