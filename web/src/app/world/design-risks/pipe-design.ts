import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskMachine } from '../../api/models/design-risk-machine';
import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import { DesignRisk, DesignRiskFamily } from '../risks/design-listing';

const MostMachinesNamed = 3;

export type PipeRisk = DesignRiskResponse & DesignRisk;

export const pipeRiskColours: Record<DesignRiskKind, string> = {
  pumpWithoutPower: '#e53935',
  pumpBuiltBackwards: '#d81b60',
  valveBuiltBackwards: '#c2185b',
  buffersInARow: '#1e88e5',
  splitWithAnUnlimitedBranch: '#00897b',
  nearTheLimit: '#fb8c00',
  shortOfHeadLift: '#b71c1c',
  bufferTooHighToFill: '#a1887f',
  fullLineWithNoLoopBack: '#5c6bc0',
  feedPipeBelowTheInput: '#7cb342',
  bufferOnAGasLine: '#ab47bc',
  secondaryOutputNotAtTheBottom: '#fdd835',
  secondaryOutputFedBack: '#f4511e',
  machinesPastAHeapServedLast: '#26c6da',
  pumpThatLiftsNothing: '#90a4ae',
  pumpOnAGasLine: '#b0bec5',
};

export const placementTexts: Record<SecondaryOutputPlacement, string> = {
  comesLast: 'comes last',
  sharesEvenly: 'shares evenly',
};

export function pipeDesign(
  buildingName: (className: string) => string,
): DesignRiskFamily<PipeRisk, DesignRiskOrder> {
  return {
    orderTitles: {
      stopsTheFlow: 'Stops the flow',
      canStopAMachineLater: 'Can stop a machine later',
      worksBadly: 'Works badly',
      needless: 'Needless',
    },
    colourOf: (kind) => pipeRiskColours[kind],
    named: 'pipe design risks',
    noneText: 'No pipe design risks stand here.',
    unusedWord: 'unconnected',
    unusedText: (count) => `Show ${count} more on unconnected networks (no machine on them yet)`,
    placeOf: ({ pieceClassName, placement }) =>
      placement
        ? `${buildingName(pieceClassName)}: ${placementTexts[placement]}`
        : buildingName(pieceClassName),
    concernsOf: ({ machines }) => machineSummary(machines, buildingName),
  };
}

function machineSummary(
  machines: DesignRiskMachine[],
  name: (className: string) => string,
): string {
  if (machines.length === 0) return 'no machines';
  const counts = new Map<string, number>();
  for (const machine of machines) {
    const named = name(machine.className);
    counts.set(named, (counts.get(named) ?? 0) + 1);
  }
  const named = [...counts.entries()]
    .sort(([, one], [, other]) => other - one)
    .map(([building, count]) => (count > 1 ? `${building} ×${count}` : building));
  const shown = named.slice(0, MostMachinesNamed).join(', ');
  return named.length > MostMachinesNamed
    ? `${shown} and ${named.length - MostMachinesNamed} more`
    : shown;
}
