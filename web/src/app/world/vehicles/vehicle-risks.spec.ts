import { signal } from '@angular/core';

import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { vehicleRisks } from './vehicle-risks';

const deadEnd: VehiclePathDesignRiskResponse = {
  kind: 'deadEnd',
  numbers: [],
  paths: ['spur', 'bend'],
  position: { x: 10, y: 20, z: 0 },
  sitsAt: 'spur',
  station: null,
  unused: false,
  way: null,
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
  sitsAt: 'depot',
  stop: null,
  vehicles: ['truck'],
  waits: [],
};

function chosen(tab: string | undefined) {
  const openTab = signal(tab);
  const picked = signal<VehiclePathDesignRiskResponse | null>(deadEnd);
  const pickedRisk = signal<VehicleRiskResponse | null>(noFuel);
  const designRequests: unknown[] = [];
  const vehicleRequests: unknown[] = [];
  const risks = vehicleRisks({
    openTab,
    design: { picked, shown: signal([]), choose: (requested) => designRequests.push(requested) },
    choice: { pickedRisk, choose: (requested) => vehicleRequests.push(requested) },
  });
  return { risks, openTab, designRequests, vehicleRequests };
}

describe('the vehicle risk of the open tab (BR-A29)', () => {
  it('lights the picked path design risk along its paths while the Path design tab is open', () => {
    const { risks } = chosen('path-design');

    expect(risks.lit()).toEqual({
      tab: 'path-design',
      risk: deadEnd,
      place: { paths: ['spur', 'bend'], position: deadEnd.position },
    });
  });

  it("lights the picked vehicle risk at its place while the Vehicles tab is open, on none of the vehicle's paths", () => {
    const { risks } = chosen('vehicles');

    expect(risks.lit()).toEqual({
      tab: 'vehicles',
      risk: noFuel,
      place: { paths: [], position: noFuel.position },
    });
  });

  it('lights nothing while another tab is open', () => {
    const { risks, openTab } = chosen('vehicles');
    openTab.set('trains');

    expect(risks.lit()).toBeNull();
  });

  it('hands a link to the choice of the tab it names', () => {
    const { risks, designRequests, vehicleRequests } = chosen(undefined);

    risks.choose({ tab: 'vehicles', kind: 'noFuelOnTheRoute', sitsAt: 'depot', chosen: 'truck' });
    risks.choose({ tab: 'path-design', kind: 'deadEnd', sitsAt: 'spur' });

    expect(vehicleRequests).toHaveLength(1);
    expect(designRequests).toHaveLength(1);
  });
});
