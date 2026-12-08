import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskMachine } from '../../api/models/design-risk-machine';
import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { escapeHtml } from '../map/map-model';

const MostMachinesNamed = 3;

export interface DesignRiskLook {
  colour: string;
  offset: [x: number, y: number];
}

export const designRiskLooks: Record<DesignRiskKind, DesignRiskLook> = {
  pumpWithoutPower: { colour: '#e53935', offset: [-15, -10] },
  pumpBuiltBackwards: { colour: '#d81b60', offset: [-5, -10] },
  valveBuiltBackwards: { colour: '#c2185b', offset: [5, -10] },
  buffersInARow: { colour: '#1e88e5', offset: [15, -10] },
  splitWithAnUnlimitedBranch: { colour: '#00897b', offset: [-15, 0] },
  nearTheLimit: { colour: '#fb8c00', offset: [-5, 0] },
  bufferTooHighToFill: { colour: '#a1887f', offset: [5, 0] },
  fullLineWithNoLoopBack: { colour: '#5c6bc0', offset: [15, 0] },
  feedPipeBelowTheInput: { colour: '#7cb342', offset: [-15, 10] },
  bufferOnAGasLine: { colour: '#ab47bc', offset: [-5, 10] },
  secondaryOutputNotAtTheBottom: { colour: '#fdd835', offset: [5, 10] },
  secondaryOutputFedBack: { colour: '#f4511e', offset: [15, 10] },
  machinesPastAHeapServedLast: { colour: '#26c6da', offset: [0, 20] },
};

export interface DesignRiskGroup {
  kind: DesignRiskKindResponse;
  risks: DesignRiskResponse[];
}

export function listedRisks(
  report: DesignRisksResponse | undefined,
  showUnconnected: boolean,
): DesignRiskResponse[] {
  return (report?.risks ?? []).filter((risk) => showUnconnected || !risk.unconnected);
}

export function designRiskGroups(
  report: DesignRisksResponse | undefined,
  listed: DesignRiskResponse[],
): DesignRiskGroup[] {
  return (report?.kinds ?? [])
    .map((kind) => ({ kind, risks: listed.filter((risk) => risk.kind === kind.kind) }))
    .sort((one, other) => rankInTheList(one) - rankInTheList(other));
}

function rankInTheList(group: DesignRiskGroup): number {
  if (!group.kind.checked) return 2;
  return group.risks.length > 0 ? 0 : 1;
}

export interface DesignRiskNames {
  piece: (id: string) => string;
  building: (className: string) => string;
}

export function designRiskNames(
  world: WorldMapResponse | undefined,
  building: (className: string) => string,
): DesignRiskNames {
  const classes = new Map(
    [...(world?.conveyors ?? []), ...(world?.logistics ?? [])].map((piece) => [
      piece.id,
      piece.className,
    ]),
  );
  return {
    piece: (id) => {
      const className = classes.get(id);
      return className ? building(className) : id;
    },
    building,
  };
}

export function machineSummary(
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

export function numberText(number: DesignRiskNumber): string {
  const value = number.value.toLocaleString('en-US', { maximumFractionDigits: 1 });
  return `${number.name}: ${value} ${number.unit}`;
}

export const placementTexts: Record<SecondaryOutputPlacement, string> = {
  comesLast: 'comes last',
  sharesEvenly: 'shares evenly',
};

export function designRiskPopup(
  risk: DesignRiskResponse,
  title: string,
  names: DesignRiskNames,
): string {
  const placement = risk.placement ? [placementTexts[risk.placement]] : [];
  return [
    `<strong>${escapeHtml(title)}</strong>`,
    ...[
      names.piece(risk.piece),
      machineSummary(risk.machines, names.building),
      ...risk.numbers.map(numberText),
      ...placement,
    ].map(escapeHtml),
  ].join('<br>');
}
