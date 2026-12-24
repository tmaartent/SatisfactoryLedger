import { AnalysisResponse } from '../api/models/analysis-response';
import { GeneratorFinding } from '../api/models/generator-finding';
import { MachineFinding } from '../api/models/machine-finding';
import { MapConveyor } from '../api/models/map-conveyor';
import { MapTruckStation } from '../api/models/map-truck-station';
import { percent, perMinute } from '../shared/display';
import { MachineOwner, TracedFactory, machineOwners } from './area/factory-outlines';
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

export interface ConveyorText {
  bottleneck: string | null;
  looseEnds: string | null;
  contents: { label: 'In it (m³)' | 'On it'; contents: Contents } | null;
  inTheModel: InTheModel | null;
  headLift: string | null;
}

export interface BuildingText {
  finding: MachineFinding | GeneratorFinding | undefined;
  status: string | null;
  burns: string | null;
  station: string[];
  inTheModel: InTheModel | null;
  owner: MachineOwner | undefined;
}

export interface BuildableText {
  building(id: string): BuildingText;
  conveyor(conveyor: ConveyorPiece): ConveyorText;
}

export function buildableText(
  facts: BuildableFacts,
  itemName: (item: string) => string,
): BuildableText {
  const bottlenecks = byId(facts.analysis?.bottlenecks ?? []);
  const pipeFlows = byId(facts.analysis?.pipeFlows ?? []);
  const findings = byId<MachineFinding | GeneratorFinding>([
    ...(facts.analysis?.machines ?? []),
    ...(facts.analysis?.generators ?? []),
  ]);
  const refuelled = refuellingFindings(facts.analysis);
  const truckStations = byId(facts.truckStations);
  const owners = machineOwners(facts.factories);
  return {
    building: (id) => {
      const finding = findings.get(id);
      const refuelling = refuelled.get(id);
      const refuels = refuelling ? describeRefuelling(refuelling, itemName) : undefined;
      const station = truckStations.get(id);
      return {
        finding,
        status: finding ? `${statusLabels[finding.limit]} · ${percent(finding.utilisation)}` : null,
        burns: finding && 'fuel' in finding ? finding.fuel : null,
        station: station
          ? [
              ...(station.name ? [station.name] : []),
              ...truckStationLines(station, itemName, refuels),
            ]
          : [],
        inTheModel: station ? null : inTheModelSays(refuels),
        owner: owners.get(id),
      };
    },
    conveyor: (conveyor) => {
      const bottleneck = bottlenecks.get(conveyor.id);
      const flow = pipeFlows.get(conveyor.id);
      return {
        bottleneck: bottleneck
          ? `carries ${perMinute(bottleneck.flow)} of ${perMinute(bottleneck.capacity)}, ${perMinute(bottleneck.offeredMore)} more offered`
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

function inTheModelSays(text: string | undefined): InTheModel | null {
  return text === undefined ? null : { label: 'In the model', text };
}

function byId<Finding extends { id: string }>(findings: readonly Finding[]): Map<string, Finding> {
  return new Map(findings.map((finding) => [finding.id, finding]));
}
