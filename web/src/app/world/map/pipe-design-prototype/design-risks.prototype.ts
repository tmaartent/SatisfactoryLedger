// PROTOTYPE (branch prototype/pipe-design-ui): three variants of a "Pipe design" sidebar tab on the existing map page,
// switchable via ?variant=A|B|C. Data: the probe's export of the owner's world (public/pipe-design.prototype.json),
// shaped like #133's design-risks contract. Throw away once a variant has won.
import { Injectable, computed, signal } from '@angular/core';

export interface PrototypeRisk {
  rule: string;
  pages: string | null;
  name: string;
  piece: string;
  pieceName: string;
  focus: string;
  at: { x: number; y: number; z: number } | null;
  network: number;
  fluid: string | null;
  machines: { id: string; name: string; className: string; role: string }[];
  nothingFeeds: boolean;
  what: string;
}

/** One colour per rule, for the map markers and the chips. */
export const ruleColours: Record<string, string> = {
  '6': '#e53935',
  '7': '#8e24aa',
  '10': '#fb8c00',
  '14': '#d81b60',
  '17': '#6d4c41',
  '20': '#1e88e5',
  '21': '#c2185b',
  '23': '#00897b',
  '24': '#3949ab',
  '30': '#7cb342',
  '33': '#f4511e',
  VIP: '#fdd835',
};

@Injectable({ providedIn: 'root' })
export class PipeDesignPrototype {
  readonly risks = signal<PrototypeRisk[]>([]);
  /** Variant C: the rules shown on the map. */
  readonly shownRules = signal<Set<string>>(new Set(Object.keys(ruleColours)));
  readonly showUnfed = signal(true);

  readonly byRule = computed(() => {
    const groups = new Map<string, PrototypeRisk[]>();
    for (const risk of this.risks())
      groups.set(risk.rule, [...(groups.get(risk.rule) ?? []), risk]);
    return [...groups.entries()].map(([rule, risks]) => ({
      rule,
      name: risks[0].name,
      pages: risks[0].pages,
      risks,
    }));
  });

  readonly byNetwork = computed(() => {
    const groups = new Map<number, PrototypeRisk[]>();
    for (const risk of this.risks())
      groups.set(risk.network, [...(groups.get(risk.network) ?? []), risk]);
    return [...groups.entries()]
      .map(([network, risks]) => ({
        network,
        risks,
        fluid: risks[0].fluid,
        machines: risks[0].machines,
        unfed: risks[0].nothingFeeds,
      }))
      .sort((a, b) => b.risks.length - a.risks.length);
  });

  readonly onMap = computed(() =>
    this.risks().filter(
      (risk) => this.shownRules().has(risk.rule) && (this.showUnfed() || !risk.nothingFeeds),
    ),
  );

  constructor() {
    void fetch('/pipe-design.prototype.json')
      .then((response) => response.json())
      .then((risks: PrototypeRisk[]) => this.risks.set(risks));
  }

  toggle(rule: string): void {
    const shown = new Set(this.shownRules());
    if (shown.has(rule)) shown.delete(rule);
    else shown.add(rule);
    this.shownRules.set(shown);
  }
}

/** "Blender (Fused Modular Frame) ×2, Water Extractor": the machines on a network, counted by name. */
export function machineSummary(machines: PrototypeRisk['machines'], most = 3): string {
  const counts = new Map<string, number>();
  for (const machine of machines) counts.set(machine.name, (counts.get(machine.name) ?? 0) + 1);
  const parts = [...counts.entries()].map(([name, count]) =>
    count > 1 ? `${name} ×${count}` : name,
  );
  return parts.length > most
    ? `${parts.slice(0, most).join(', ')} and ${parts.length - most} more`
    : parts.join(', ') || 'no machines';
}
