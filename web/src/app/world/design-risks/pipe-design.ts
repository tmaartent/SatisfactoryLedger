import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisk, DesignRiskFamily } from '../risks/design-listing';
import { machineSummary, pipeDesignLooks, placementTexts } from './design-risk-list';

export type PipeRisk = DesignRiskResponse & DesignRisk;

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
    colourOf: (kind) => pipeDesignLooks[kind].colour,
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
