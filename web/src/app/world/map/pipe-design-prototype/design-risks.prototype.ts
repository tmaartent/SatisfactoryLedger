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
  '24': {
    title: 'A full line with no loop back',
    summary:
      "One pipe carries a full 600 m³/min to several machines and its end doesn't loop back, so the last machines get less. Join the end back to the start.",
  },
  '30': '#7cb342',
  '33': '#f4511e',
  VIP: '#fdd835',
};

/** Variant D: each rule as the player reads it, a title and what the manual says, instead of our own rule numbers. */
export const ruleTexts: Record<string, { title: string; summary: string }> = {
  '6': {
    title: 'A pump without power',
    summary:
      'An unpowered pump lifts nothing: past it, fluid reaches no higher than it already did.',
  },
  '7': {
    title: 'A fluid buffer on a gas line',
    summary: 'The manual says not to put a fluid buffer on a gas line.',
  },
  '10': {
    title: 'Near the limit',
    summary: 'Fluid gets over this pipe, but only just: a little higher and the flow stops.',
  },
  '14': {
    title: 'A pump built backwards',
    summary: 'The pump pushes towards where the fluid comes from, not away from it.',
  },
  '17': {
    title: 'A buffer too high to fill',
    summary: "What feeds it can't lift fluid to the buffer's top, so it never fills.",
  },
  '20': {
    title: 'Buffers in a row',
    summary:
      'Fluid must pass through one buffer to reach the next. Put buffers side by side, not in a row.',
  },
  '21': {
    title: 'A valve built backwards',
    summary:
      'The valve points towards where the fluid comes from, so its limit works the wrong way.',
  },
  '23': {
    title: 'A split with an unlimited branch',
    summary:
      'Where a pipe splits, a branch without a valve takes what it can and starves the branches with one; or the valves together let through less than is put in.',
  },
  '24': {
    title: 'A full pipe into a tree',
    summary:
      'One full Mk.2 (600 m³/min) feeds several machines with no loop, so the last ones get less. Close it into a loop.',
  },
  '30': {
    title: 'A feed pipe below the input',
    summary:
      "The pipe dips more than 1 m below the machine's input, so fluid has to climb back up into it.",
  },
  '33': {
    title: 'A secondary output fed back',
    summary:
      "A machine's secondary output shares a line with another source, and together they put in more than is taken. When the secondary output backs up, its machine stops making its main product.",
  },
  VIP: {
    title: 'A secondary output not at the bottom',
    summary:
      'Where a secondary output meets another source, it should come in lowest so it goes first. Higher it comes last; level it shares evenly. When it backs up, its machine stops.',
  },
};

/** The stations a network can hold without anything being built on it yet. */
const stations = [
  'Build_TrainDockingStationLiquid_C',
  'Build_FluidTruckStation_C',
  'Build_TrainDockingStation_C',
];

/** A network with no machine or extractor on it: only stations and buffers, like an unused blueprint's. */
export function unconnected(risk: PrototypeRisk): boolean {
  return (
    risk.nothingFeeds || risk.machines.every((machine) => stations.includes(machine.className))
  );
}

/** Near the limit: how far the pipe's top is below what the max head lift reaches, from the probe's text. */
export function metresLeft(risk: PrototypeRisk): string | null {
  const top = /top ([+-][\d.]+) m/.exec(risk.what);
  const max = /([+-][\d.]+) m at the max/.exec(risk.what);
  return top && max
    ? `${(Number(max[1]) - Number(top[1])).toFixed(1)} m left before the max head lift`
    : null;
}

@Injectable({ providedIn: 'root' })
export class PipeDesignPrototype {
  readonly risks = signal<PrototypeRisk[]>([]);
  /** Variant C: the rules shown on the map. */
  readonly shownRules = signal<Set<string>>(new Set(Object.keys(ruleColours)));
  readonly showUnfed = signal(true);
  /** Variant D: networks with no machine or extractor, hidden unless asked for. */
  readonly showUnconnected = signal(false);
  readonly connected = computed(() =>
    this.risks().filter((risk) => this.showUnconnected() || !unconnected(risk)),
  );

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
      (risk) =>
        this.shownRules().has(risk.rule) &&
        (this.showUnfed() || !risk.nothingFeeds) &&
        (this.showUnconnected() || !unconnected(risk)),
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
