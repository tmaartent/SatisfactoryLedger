import { MachineLimit } from '../api/models/machine-limit';
import { MapConveyor } from '../api/models/map-conveyor';

export type MachineStatus = MachineLimit | 'unknown';

export type ConveyorLook = 'trouble' | 'shortOfHeadLift' | MapConveyor['kind'];

export const statusColours: Record<MachineStatus, string> = {
  none: '#4caf50',
  starved: '#ef5350',
  outputBlocked: '#ffa726',
  noRecipe: '#9e9e9e',
  unknown: '#78909c',
};

export const purityColours: Record<string, string> = {
  impure: '#e53935',
  normal: '#fdd835',
  pure: '#43a047',
};

export const conveyorColours: Record<ConveyorLook, string> = {
  trouble: '#ef5350',
  shortOfHeadLift: '#ffa726',
  belt: '#90a4ae',
  pipe: '#4dd0e1',
};

export const LogisticsFillOnTheMap = '#546e7a';

const LogisticsColour = '#78909c';
const ConsumerColour = '#ab47bc';
const ProviderColours = { map: '#42a5f5', '3d': LogisticsColour };

export function conveyorLook(
  conveyor: Pick<MapConveyor, 'kind' | 'looseEnds' | 'headLift'>,
  isBottleneck: boolean,
): ConveyorLook {
  if (isBottleneck || conveyor.looseEnds > 0) return 'trouble';
  return conveyor.headLift?.status === 'shortOfHeadLift' ? 'shortOfHeadLift' : conveyor.kind;
}

export function buildingColour(
  kind: 'machine' | 'provider' | 'logistics' | 'consumer',
  status: MachineStatus | undefined,
  view: 'map' | '3d',
): string {
  if (kind === 'provider') return ProviderColours[view];
  if (kind === 'logistics') return LogisticsColour;
  if (status) return statusColours[status];
  return kind === 'machine' ? statusColours.unknown : ConsumerColour;
}

export function providerEdgeOnTheMap(purity: string | null | undefined): string {
  return purity ? purityColours[purity] : ProviderColours.map;
}
