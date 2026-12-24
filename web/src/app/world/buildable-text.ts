import { AnalysisResponse } from '../api/models/analysis-response';
import { GeneratorFinding } from '../api/models/generator-finding';
import { MachineFinding } from '../api/models/machine-finding';
import { MapConveyor } from '../api/models/map-conveyor';
import { MapTruckStation } from '../api/models/map-truck-station';
import { percent, perMinute } from '../shared/display';
import {
  MachineOwner,
  OutlinedFactory,
  TracedFactory,
  factoriesOf,
  machineOwners,
} from './area/factory-outlines';
import { LimitFacts, LimitParts, limitParts } from './limit-text';
import {
  Contents,
  describePipeFlow,
  describeRefuelling,
  headLiftLook,
  refuellingFindings,
  statusLabels,
} from './map/map-model';
import { truckStationLines } from './vehicles/vehicle-path-facts';

export interface BuildableFacts {
  analysis:
    | Pick<
        AnalysisResponse,
        'bottlenecks' | 'pipeFlows' | 'machines' | 'generators' | 'dronePorts' | 'truckStations'
      >
    | undefined;
  truckStations: readonly MapTruckStation[];
  factories: readonly TracedFactory[];
}

export type ConveyorPiece = Pick<
  MapConveyor,
  'id' | 'kind' | 'contents' | 'looseEnds' | 'headLift'
>;

export interface InTheModel {
  label: 'In the model';
  text: string;
}

export interface BuildableNames {
  item(id: string): string;
  recipe(id: string): string;
}

export interface BuildingPiece {
  id: string;
  kind: 'machine' | 'provider' | 'logistics' | 'consumer';
  recipe?: string | null;
  inputContents?: Contents | null;
  outputContents?: Contents | null;
  contents?: Contents | null;
}

export interface Held {
  label: 'Holds' | 'Waiting to leave';
  contents: Contents;
}

export interface ConveyorText {
  bottleneck: { title: 'Bottleneck'; carries: string } | null;
  looseEnds: string | null;
  contents: { label: 'In it (m³)' | 'On it'; contents: Contents } | null;
  inTheModel: InTheModel | null;
  headLift: string | null;
}

export interface BuildingText {
  finding: MachineFinding | GeneratorFinding | undefined;
  recipe: string | null;
  status: string | null;
  why: LimitParts | null;
  burns: string | null;
  holds: Held[];
  station: string[];
  inTheModel: InTheModel | null;
  owner: MachineOwner | undefined;
  factories: OutlinedFactory[];
  oneFactoryAtMost: string | null;
}

export interface BuildableText {
  building(building: BuildingPiece): BuildingText;
  conveyor(conveyor: ConveyorPiece): ConveyorText;
}

export function buildableText(facts: BuildableFacts, names: BuildableNames): BuildableText {
  const itemName = (item: string) => names.item(item);
  const bottlenecks = byId(facts.analysis?.bottlenecks ?? []);
  const pipeFlows = byId(facts.analysis?.pipeFlows ?? []);
  const findings = byId<MachineFinding | GeneratorFinding>([
    ...(facts.analysis?.machines ?? []),
    ...(facts.analysis?.generators ?? []),
  ]);
  const refuelled = refuellingFindings(facts.analysis);
  const truckStations = byId(facts.truckStations);
  const truckStationFindings = byId(facts.analysis?.truckStations ?? []);
  const owners = machineOwners(facts.factories);
  return {
    building: (building) => {
      const { id } = building;
      const finding = findings.get(id);
      const refuelling = refuelled.get(id);
      const refuels = refuelling ? describeRefuelling(refuelling, itemName) : undefined;
      const station = truckStations.get(id);
      const owner = owners.get(id);
      const factories = owner ? factoriesOf(owner) : [];
      return {
        finding,
        recipe: building.recipe ? names.recipe(building.recipe) : null,
        status: finding
          ? `${statusLabels[finding.limit]} · ${percent(finding.utilisation)}`
          : building.kind === 'machine'
            ? statusLabels.unknown
            : null,
        why: finding ? why(finding) : null,
        burns: finding && 'fuel' in finding ? finding.fuel : null,
        holds: [
          ...held('Holds', building.inputContents),
          ...held('Waiting to leave', building.outputContents),
          ...held('Holds', building.contents),
        ],
        factories,
        oneFactoryAtMost: factories.length > 1 ? 'a machine belongs to one factory at most' : null,
        station: station
          ? [
              ...(station.name ? [station.name] : []),
              ...truckStationLines(station, itemName, truckStationFindings.get(id)),
            ]
          : [],
        inTheModel: station ? null : inTheModelSays(refuels),
        owner,
      };
    },
    conveyor: (conveyor) => {
      const bottleneck = bottlenecks.get(conveyor.id);
      const flow = pipeFlows.get(conveyor.id);
      return {
        bottleneck: bottleneck
          ? {
              title: 'Bottleneck',
              carries: `carries ${perMinute(bottleneck.flow)} of ${perMinute(bottleneck.capacity)}, ${perMinute(bottleneck.offeredMore)} more offered`,
            }
          : null,
        looseEnds:
          conveyor.looseEnds > 0
            ? `${conveyor.looseEnds === 1 ? 'One end' : 'Both ends'} connected to nothing`
            : null,
        contents: conveyor.contents
          ? {
              label: conveyor.kind === 'pipe' ? 'In it (m³)' : 'On it',
              contents: conveyor.contents,
            }
          : null,
        inTheModel: inTheModelSays(flow && describePipeFlow(flow, itemName)),
        headLift: conveyor.headLift ? headLiftLook(conveyor.headLift).sentence : null,
      };
    },
  };
}

function why(finding: LimitFacts): LimitParts | null {
  const parts = limitParts(finding);
  return parts.before || parts.items.length > 0 ? parts : null;
}

function held(label: Held['label'], contents: Contents | null | undefined): Held[] {
  return contents ? [{ label, contents }] : [];
}

function inTheModelSays(text: string | undefined): InTheModel | null {
  return text === undefined ? null : { label: 'In the model', text };
}

function byId<Finding extends { id: string }>(findings: readonly Finding[]): Map<string, Finding> {
  return new Map(findings.map((finding) => [finding.id, finding]));
}
