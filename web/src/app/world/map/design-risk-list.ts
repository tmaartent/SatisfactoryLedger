import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskMachine } from '../../api/models/design-risk-machine';
import { DesignRiskNumber } from '../../api/models/design-risk-number';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { SecondaryOutputPlacement } from '../../api/models/secondary-output-placement';

const MachinesNamed = 3;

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
    .sort((one, other) => standing(one) - standing(other));
}

function standing(group: DesignRiskGroup): number {
  if (!group.kind.checked) return 2;
  return group.risks.length > 0 ? 0 : 1;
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
  const shown = named.slice(0, MachinesNamed).join(', ');
  return named.length > MachinesNamed ? `${shown} and ${named.length - MachinesNamed} more` : shown;
}

export function numberText(number: DesignRiskNumber): string {
  const value = number.value.toLocaleString('en-US', { maximumFractionDigits: 1 });
  return `${number.name}: ${value} ${number.unit}`;
}

export const placementTexts: Record<SecondaryOutputPlacement, string> = {
  comesLast: 'comes last',
  sharesEvenly: 'shares evenly',
};
