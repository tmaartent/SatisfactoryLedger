import { DesignRiskPosition } from '../../api/models/design-risk-position';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { RiskOfTheOpenTab, riskOfTheOpenTab } from '../risks/risk-choice';
import { PathDesignChoice, PathDesignTabKey } from './path-design-choice';
import { VehicleChoice, VehiclesTabKey } from './vehicle-choice';

export interface VehicleRiskPlace {
  readonly paths: string[];
  readonly position: DesignRiskPosition | null;
}

export type VehicleRisks = RiskOfTheOpenTab<
  typeof PathDesignTabKey,
  VehiclePathDesignRiskResponse,
  typeof VehiclesTabKey,
  VehicleRiskResponse,
  VehicleRiskPlace
>;

export function vehicleRisks(view: {
  openTab: () => string | undefined;
  design: Pick<PathDesignChoice, 'picked' | 'shown' | 'choose'>;
  choice: Pick<VehicleChoice, 'pickedRisk' | 'choose'>;
}): VehicleRisks {
  return riskOfTheOpenTab({
    openTab: view.openTab,
    design: {
      tab: PathDesignTabKey,
      picked: view.design.picked,
      shown: view.design.shown,
      placeOf: ({ paths, position }): VehicleRiskPlace => ({ paths, position }),
      choose: (requested) => view.design.choose(requested),
    },
    underOne: {
      tab: VehiclesTabKey,
      picked: view.choice.pickedRisk,
      placeOf: ({ position }): VehicleRiskPlace => ({ paths: [], position }),
      choose: (requested) => view.choice.choose(requested),
    },
  });
}
