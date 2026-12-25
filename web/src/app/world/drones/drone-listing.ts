import { DronePortResponse } from '../../api/models/drone-port-response';
import { DroneRiskOrder } from '../../api/models/drone-risk-order';
import { DroneRiskResponse } from '../../api/models/drone-risk-response';
import { DronesResponse } from '../../api/models/drones-response';
import { QueueingResponse } from '../../api/models/queueing-response';
import { fromMetres } from '../map/map-model';
import { numberText } from '../risk-number';
import { routeColours } from '../route-colours';
import { DesignRiskDetails, Risk } from '../risks/design-listing';
import { kindOf } from '../risks/risk-kind';
import { FlightLine, flightLine, MapPoint } from './flight-line';

export interface ListedDroneRisk extends Risk, DesignRiskDetails {
  readonly numbers: readonly string[];
  readonly at: MapPoint;
}

interface DroneRow {
  readonly id: string;
  readonly colour: string;
  readonly name: string;
  readonly risks: readonly ListedDroneRisk[];
  readonly wasQueueing: string | null;
}

export interface ListedDrone extends DroneRow {
  readonly kind: 'flight';
  readonly line: FlightLine;
}

export interface PortWithoutAFlight extends DroneRow {
  readonly kind: 'portWithoutAFlight';
  readonly at: MapPoint;
}

export type DroneListing =
  | { readonly state: 'pending' }
  | { readonly state: 'failed'; readonly reason: string }
  | { readonly state: 'notRead'; readonly risksNotChecked: string | null }
  | {
      readonly state: 'ready';
      readonly drones: readonly ListedDrone[];
      readonly rows: readonly (ListedDrone | PortWithoutAFlight)[];
      readonly riskKinds: DronesResponse['riskKinds'];
    };

const orderTitles: Record<DroneRiskOrder, string> = {
  stopsTheDrone: 'Stops the drone',
  stopsItLater: 'Stops it later',
  delaysOrWastes: 'Delays or wastes',
};

export function droneListing(
  answer: DronesResponse | undefined,
  failed: string | null,
): DroneListing {
  if (failed !== null) return { state: 'failed', reason: failed };
  if (!answer) return { state: 'pending' };
  if (!answer.holdsDrones)
    return { state: 'notRead', risksNotChecked: answer.risksNotCheckedBecause };

  const risks = answer.risks.map((risk) => listedRisk(answer, risk));
  const risksAt = (indexes: readonly number[]) => indexes.map((index) => risks[index]);
  const colours = routeColours([...answer.drones, ...answer.ports.map(({ port }) => port)]);
  const colourOf = (id: string) => colours.get(id) ?? '';
  const drones = answer.drones.flatMap(({ id, home, pairedWith, queueing, riskIndexes }) =>
    pairedWith
      ? {
          home: home.name,
          firstRisk: riskIndexes.at(0),
          row: {
            kind: 'flight',
            id,
            colour: colourOf(id),
            name: `${portName(home)} → ${portName(pairedWith)}`,
            risks: risksAt(riskIndexes),
            wasQueueing: queueing && wasQueueing(queueing),
            line: flightLine(home.position, pairedWith.position),
          } satisfies ListedDrone,
        }
      : [],
  );
  const queueingFactOfItsDrone = ({ id }: DronePortResponse): string | null => {
    const queueing = answer.drones.find(
      ({ home, queueing }) => home.id === id && queueing,
    )?.queueing;
    return queueing ? wasQueueing(queueing) : null;
  };
  const portsWithoutAFlight = answer.ports
    .filter(({ riskIndexes }) => riskIndexes.length > 0)
    .map(({ port, riskIndexes }) => ({
      home: port.name,
      firstRisk: riskIndexes.at(0),
      row: {
        kind: 'portWithoutAFlight',
        id: port.id,
        colour: colourOf(port.id),
        name: portName(port),
        risks: risksAt(riskIndexes),
        wasQueueing: queueingFactOfItsDrone(port),
        at: fromMetres(port.position),
      } satisfies PortWithoutAFlight,
    }));
  return {
    state: 'ready',
    drones: drones.map(({ row }) => row),
    rows: [...drones, ...portsWithoutAFlight].sort(byFirstRiskThenHome).map(({ row }) => row),
    riskKinds: answer.riskKinds,
  };
}

function listedRisk({ riskKinds }: DronesResponse, risk: DroneRiskResponse): ListedDroneRisk {
  const kind = kindOf(riskKinds, risk);
  return {
    kind: risk.kind,
    sitsAt: risk.port.id,
    order: kind ? orderTitles[kind.order] : '',
    title: kind?.title ?? risk.kind,
    summary: kind?.summary ?? '',
    place: portName(risk.port),
    numbers: risk.numbers.map(numberText),
    at: fromMetres(risk.port.position),
  };
}

interface InTheOrderOfTheRisks {
  readonly home: string;
  readonly firstRisk: number | undefined;
}

const AfterEveryRisk = Number.MAX_VALUE;

const byFirstRiskThenHome = (a: InTheOrderOfTheRisks, b: InTheOrderOfTheRisks): number =>
  (a.firstRisk ?? AfterEveryRisk) - (b.firstRisk ?? AfterEveryRisk) ||
  Number(!a.home) - Number(!b.home) ||
  a.home.localeCompare(b.home);

const portName = ({ name }: DronePortResponse): string => name || 'Unnamed';

const wasQueueing = ({ port, seconds }: QueueingResponse): string =>
  `Was queueing at ${portName(port)} for ${minutesAndSeconds(seconds)}`;

function minutesAndSeconds(seconds: number): string {
  const whole = Math.round(seconds);
  const minutes = Math.floor(whole / 60);
  return minutes > 0 ? `${minutes} min ${whole % 60} s` : `${whole} s`;
}
