import { DroneRiskKind } from '../../api/models/drone-risk-kind';
import { pickedColour } from '../route-colours';

const WithoutARisk = '#ffffff';

const riskColours: Record<DroneRiskKind, string> = {
  portWithoutPower: '#18ffff',
  droneWithoutPairing: '#ce93d8',
  pairingWithoutDrone: '#448aff',
  noFuelAtEitherPort: '#ff9800',
  crowdedPort: '#ff5252',
  nothingToCarry: '#ffca28',
};

export function droneColour(
  { risks }: { readonly risks: readonly { readonly kind: DroneRiskKind }[] },
  chosen: boolean,
): string {
  const first = risks.at(0);
  if (first) return riskColours[first.kind];
  return chosen ? pickedColour : WithoutARisk;
}
