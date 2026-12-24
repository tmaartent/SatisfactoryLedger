// PROTOTYPE (#466), throwaway: the snapshot's real drone ports with MADE-UP pairings, since the API doesn't send them.
// The times are #465's: 51 s a visit, one drone at a time, a round trip of 102 s + 2 × distance ÷ speed.
// The kinds of risk are examples; which ones there are is #467's question.
import { AnalysisResponse } from '../../api/models/analysis-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { toMapPoint } from './map-model';

export type RiskKind = 'crowded' | 'noFuel' | 'nothingToLoad' | 'noPairing';

export const RiskNames: Record<RiskKind, string> = {
  crowded: 'Crowded port',
  noFuel: 'No fuel at either port',
  nothingToLoad: 'Nothing to load',
  noPairing: 'Drone without a pairing',
};

export interface Risk {
  id: string;
  kind: RiskKind;
  port: Port;
  drones: Drone[];
  text: string;
}
export interface Port {
  id: string;
  name: string;
  at: [number, number];
  item: string;
  load: number;
  risks: Risk[];
}
export interface Drone {
  id: string;
  name: string;
  cargo: string;
  home: Port;
  paired: Port;
  distance: number;
  roundTrip: number;
  risks: Risk[];
}
export interface DroneWorld {
  ports: Port[];
  drones: Drone[];
  risks: Risk[];
}

const VisitSeconds = 51;
const MetresPerSecond = 75;
const DronesAtTheBusyPort = 7;

export function droneWorld(
  world: WorldMapResponse | undefined,
  analysis: AnalysisResponse | undefined,
  itemName: (item: string) => string,
): DroneWorld {
  const items = new Map(
    (analysis?.unknownSupply ?? []).map((supply) => [supply.id, Object.keys(supply.delivered)[0]]),
  );
  const portsOf = (
    buildings: { id: string; className: string; position: Parameters<typeof toMapPoint>[0] }[],
  ) =>
    buildings
      .filter((building) => building.className === 'Build_DroneStation_C')
      .sort((a, b) => scatter(a.id) - scatter(b.id))
      .map((building): Port => {
        const item = items.get(building.id);
        return {
          id: building.id,
          name: '',
          at: toMapPoint(building.position),
          item: item ? itemName(item) : 'Cargo',
          load: 0,
          risks: [],
        };
      });
  const unloading = portsOf(world?.providers ?? []);
  const loading = portsOf(world?.consumers ?? []);
  const ports = [...unloading, ...loading];
  ports.forEach((port, i) => (port.name = `Port ${i + 1}`));
  const drones: Drone[] = [];
  if (unloading.length < 2 || loading.length < 4) return { ports, drones, risks: [] };

  const fly = (home: Port, paired: Port, cargo: string) => {
    const distance = Math.hypot(home.at[0] - paired.at[0], home.at[1] - paired.at[1]);
    drones.push({
      id: home.id,
      name: `Drone ${drones.length + 1}`,
      cargo,
      home,
      paired,
      distance,
      roundTrip: 2 * VisitSeconds + (2 * distance) / MetresPerSecond,
      risks: [],
    });
  };
  const [unpaired, ...homes] = loading;
  homes.forEach((home, i) => {
    const paired =
      i < DronesAtTheBusyPort
        ? unloading[0]
        : unloading[1 + ((i - DronesAtTheBusyPort) % (unloading.length - 1))];
    fly(home, paired, paired.item);
  });
  // Two ports flying to each other.
  const there = drones[DronesAtTheBusyPort];
  if (there) fly(there.paired, there.home, 'Empty containers');

  for (const drone of drones)
    for (const port of [drone.home, drone.paired]) port.load += VisitSeconds / drone.roundTrip;

  const risks: Risk[] = [];
  const add = (kind: RiskKind, port: Port, atRisk: Drone[], text: string) => {
    const risk = { id: `${kind}-${port.id}`, kind, port, drones: atRisk, text };
    risks.push(risk);
    port.risks.push(risk);
    for (const drone of atRisk) drone.risks.push(risk);
  };
  for (const port of ports.filter(({ load }) => load > 1)) {
    const using = drones.filter((d) => d.home === port || d.paired === port);
    const busy = Math.round(port.load * 100);
    add(
      'crowded',
      port,
      using,
      `${port.name}: ${using.length} drones need its dock ${busy}% of the time`,
    );
  }
  const calm = drones.filter((drone) => drone.risks.length === 0);
  if (calm[1])
    add('noFuel', calm[1].home, [calm[1]], `${calm[1].name} stays at ${calm[1].home.name}`);
  if (calm[2])
    add(
      'nothingToLoad',
      calm[2].home,
      [calm[2]],
      `${calm[2].name} flies empty from ${calm[2].home.name}`,
    );
  add('noPairing', unpaired, [], `${unpaired.name} has a drone that flies nowhere`);
  return { ports, drones, risks };
}

function scatter(id: string): number {
  let hash = 7;
  for (const letter of id) hash = (hash * 31 + letter.charCodeAt(0)) % 1000003;
  return hash;
}
