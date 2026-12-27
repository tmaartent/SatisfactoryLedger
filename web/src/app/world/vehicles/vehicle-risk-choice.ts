import { computed, Signal } from '@angular/core';

import { DesignRiskPosition } from '../../api/models/design-risk-position';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { loaded } from '../../shared/loaded';
import { linkTo } from '../area/see-in-3d';
import { RiskChoice, riskChoice } from '../risks/risk-choice';
import { fleetOf } from './fleet';
import {
  PathDesignChoice,
  pathDesignChoice,
  pathDesignRisks,
  PathDesignTabKey,
} from './path-design-choice';
import {
  listedIn,
  VehicleChoice,
  vehicleChoice,
  VehicleChoiceOf,
  VehiclesTabKey,
} from './vehicle-choice';
import { VehicleRiskFacts } from './vehicle-risk-facts';
import { VehicleRoute } from './vehicle-route';

export interface VehicleRiskPlace {
  readonly paths: string[];
  readonly position: DesignRiskPosition | null;
}

type RisksOfTheVehicles = RiskChoice<
  typeof PathDesignTabKey,
  VehiclePathDesignRiskResponse,
  typeof VehiclesTabKey,
  VehicleRiskResponse,
  VehicleRiskPlace
>;

export interface VehicleRiskChoice extends Pick<RisksOfTheVehicles, 'lit' | 'drawn' | 'choose'> {
  readonly litRisk: Signal<VehicleRiskFacts | null>;
  readonly litRoutes: Signal<readonly VehicleRoute[]>;
  readonly choice: VehicleChoice;
  readonly design: PathDesignChoice;
}

export interface VehicleRiskChoiceView extends VehicleChoiceOf {
  readonly openTab: () => string | undefined;
}

export function vehicleRiskChoice(view: VehicleRiskChoiceView): VehicleRiskChoice {
  const { area } = view;
  const fleet = fleetOf(view.snapshot);
  const inTheList = listedIn(area);
  const designRisks = pathDesignRisks(
    view.snapshot,
    ({ position }) => !area || (position !== null && area.holds(position)),
  );
  const risks = riskChoice({
    snapshot: view.snapshot,
    openTab: view.openTab,
    design: {
      tab: PathDesignTabKey,
      report: designRisks.report,
      placeOf: ({ paths, position }: VehiclePathDesignRiskResponse): VehicleRiskPlace => ({
        paths,
        position,
      }),
      linkTo: (pathDesignRisk, snapshot) => linkTo({ snapshot, pathDesignRisk }),
    },
    underOne: {
      tab: VehiclesTabKey,
      listed: () => loaded(fleet)?.vehicles.filter(inTheList),
      placeOf: ({ position }: VehicleRiskResponse): VehicleRiskPlace => ({ paths: [], position }),
      linkTo: (vehicleRisk, snapshot, vehicle) => linkTo({ snapshot, vehicleRisk, vehicle }),
    },
  });
  const choice = vehicleChoice(view, fleet, risks);
  const litRisk = computed(() => (risks.lit()?.tab === VehiclesTabKey ? choice.riskFacts() : null));
  return {
    litRisk,
    litRoutes: computed(() => {
      const [risk, chosen] = [litRisk(), choice.route()];
      return risk?.vehicles ?? (chosen ? [chosen] : []);
    }),
    lit: risks.lit,
    drawn: risks.drawn,
    choose: risks.choose,
    choice,
    design: pathDesignChoice(designRisks, risks),
  };
}
