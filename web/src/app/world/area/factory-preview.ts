import { ConnectionSummary } from '../../api/models/connection-summary';
import { MapConveyor } from '../../api/models/map-conveyor';
import { PositionDocument } from '../../api/models/position-document';

export function handoverPoint(
  connection: ConnectionSummary,
  direction: 'output' | 'input',
  conveyorOf: (id: string) => MapConveyor | undefined,
  positionOf: (id: string) => PositionDocument | undefined,
): PositionDocument | null {
  const first = (conveyor: MapConveyor) => conveyor.curve[0]?.location;
  const last = (conveyor: MapConveyor) => conveyor.curve[conveyor.curve.length - 1]?.location;
  const across = connection.outside ? conveyorOf(connection.outside.id) : undefined;
  if (across) return (direction === 'output' ? first(across) : last(across)) ?? null;
  const own = conveyorOf(connection.inside.id);
  if (own) return (direction === 'output' ? last(own) : first(own)) ?? null;
  return (
    positionOf(connection.inside.id) ??
    (connection.outside ? (positionOf(connection.outside.id) ?? null) : null)
  );
}
