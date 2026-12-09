import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskMachine } from '../../api/models/design-risk-machine';
import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { DesignRiskPosition } from '../../api/models/design-risk-position';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { NeedlessPartKind } from '../../api/models/needless-part-kind';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { escapeHtml } from '../map/map-model';

const MostMachinesNamed = 3;

export type PipeDesignKind = DesignRiskKind | NeedlessPartKind;

export interface PipeDesignPart {
  kind: PipeDesignKind;
  piece: string;
  position: DesignRiskPosition;
  machines: DesignRiskMachine[];
  unconnected: boolean;
  numbers: DesignRiskNumber[];
  placement?: SecondaryOutputPlacement | null;
}

export interface PipeDesignKindText {
  kind: PipeDesignKind;
  title: string;
  checked: boolean;
}

export interface PipeDesignLook {
  colour: string;
  offset: [x: number, y: number];
}

export const pipeDesignLooks: Record<PipeDesignKind, PipeDesignLook> = {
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
  pumpThatLiftsNothing: { colour: '#90a4ae', offset: [-15, 20] },
  pumpOnAGasLine: { colour: '#b0bec5', offset: [-5, 20] },
};

export interface PipeDesignGroup<
  Kind extends PipeDesignKindText = DesignRiskKindResponse,
  Part extends PipeDesignPart = DesignRiskResponse,
> {
  kind: Kind;
  parts: Part[];
}

export function listedParts<Part extends PipeDesignPart>(
  parts: Part[] | undefined,
  showUnconnected: boolean,
): Part[] {
  return (parts ?? []).filter((part) => showUnconnected || !part.unconnected);
}

export function kindGroups<Kind extends PipeDesignKindText, Part extends PipeDesignPart>(
  kinds: Kind[] | undefined,
  listed: Part[],
): PipeDesignGroup<Kind, Part>[] {
  return (kinds ?? [])
    .map((kind) => ({ kind, parts: listed.filter((part) => part.kind === kind.kind) }))
    .sort((one, other) => rankInTheList(one) - rankInTheList(other));
}

function rankInTheList(group: PipeDesignGroup<PipeDesignKindText, PipeDesignPart>): number {
  if (!group.kind.checked) return 2;
  return group.parts.length > 0 ? 0 : 1;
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
  part: PipeDesignPart,
  title: string,
  names: DesignRiskNames,
): string {
  const placement = part.placement ? [placementTexts[part.placement]] : [];
  return [
    `<strong>${escapeHtml(title)}</strong>`,
    ...[
      names.piece(part.piece),
      machineSummary(part.machines, names.building),
      ...part.numbers.map(numberText),
      ...placement,
    ].map(escapeHtml),
  ].join('<br>');
}
