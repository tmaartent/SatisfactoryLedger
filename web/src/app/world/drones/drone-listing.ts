import { DronePortResponse } from '../../api/models/drone-port-response';
import { DronesResponse } from '../../api/models/drones-response';
import { QueueingResponse } from '../../api/models/queueing-response';
import { FlightLine, flightLine } from './flight-line';

export interface ListedDrone {
  readonly id: string;
  readonly flight: string;
  readonly line: FlightLine;
  readonly wasQueueing: string | null;
}

export type DroneListing =
  | { readonly state: 'pending' }
  | { readonly state: 'failed'; readonly reason: string }
  | { readonly state: 'notRead' }
  | { readonly state: 'ready'; readonly drones: readonly ListedDrone[] };

export function droneListing(
  answer: DronesResponse | undefined,
  failed: string | null,
): DroneListing {
  if (failed !== null) return { state: 'failed', reason: failed };
  if (!answer) return { state: 'pending' };
  if (!answer.holdsDrones) return { state: 'notRead' };
  return {
    state: 'ready',
    drones: answer.drones.flatMap(({ id, home, pairedWith, queueing }) =>
      pairedWith
        ? {
            id,
            flight: `${portName(home)} → ${portName(pairedWith)}`,
            line: flightLine(home.position, pairedWith.position),
            wasQueueing: queueing && wasQueueing(queueing),
          }
        : [],
    ),
  };
}

const portName = ({ name }: DronePortResponse): string => name || 'Unnamed';

const wasQueueing = ({ port, seconds }: QueueingResponse): string =>
  `Was queueing at ${portName(port)} for ${minutesAndSeconds(seconds)}`;

function minutesAndSeconds(seconds: number): string {
  const whole = Math.round(seconds);
  const minutes = Math.floor(whole / 60);
  return minutes > 0 ? `${minutes} min ${whole % 60} s` : `${whole} s`;
}
