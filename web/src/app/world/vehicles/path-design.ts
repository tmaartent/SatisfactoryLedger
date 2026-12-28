import { DeadEndWay } from '../../api/models/dead-end-way';
import { VehiclePathDesignRiskKind } from '../../api/models/vehicle-path-design-risk-kind';
import { VehiclePathDesignRiskOrder } from '../../api/models/vehicle-path-design-risk-order';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { DesignRiskFamily } from '../risks/design-listing';
import { place } from '../risks/place';

export const onNoPath = 'on no path with a shape in the save';

const ways: Record<DeadEndWay, string> = {
  onlyArrive: 'paths only arrive',
  onlyLeave: 'paths only leave',
};

const colours: Record<VehiclePathDesignRiskKind, string> = {
  stationOffThePaths: '#d81b60',
  deadEnd: '#e53935',
};

export const pathDesign: DesignRiskFamily<
  VehiclePathDesignRiskResponse,
  VehiclePathDesignRiskOrder
> = {
  orderTitles: { stopsVehicles: 'Stops vehicles' },
  colourOf: (kind) => colours[kind],
  named: 'vehicle path design risks',
  noneText: 'No vehicle path design risks stand here.',
  unusedWord: 'unused',
  unusedText: (count) => `Unused vehicle path networks too (${count} more)`,
  placeOf: (risk) => {
    const site = risk.kind === 'deadEnd' ? 'Path node' : risk.station || 'Truck station';
    const at = place(site, risk.position, onNoPath);
    return risk.way ? `${at}: ${ways[risk.way]}` : at;
  },
  concernsOf: () => null,
};
