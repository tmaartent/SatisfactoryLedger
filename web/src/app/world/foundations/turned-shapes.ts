import { FoundationPieceResponse } from '../../api/models/foundation-piece-response';
import { FoundationShapeResponse } from '../../api/models/foundation-shape-response';
import { FoundationsResponse } from '../../api/models/foundations-response';
import { Position } from '../../shared/display';
import { rotate } from '../area/area-model';

export interface Turned {
  readonly box: FoundationShapeResponse;
  readonly tilted: boolean;
  at(a: number, b: number, up: number): Position;
}

const Untilted = 0.001;

export function eachTurnedShape<T extends object>(
  { shapes, rotations }: Pick<FoundationsResponse, 'shapes' | 'rotations'>,
  make: (turned: Turned) => T,
): (piece: Pick<FoundationPieceResponse, 'shape' | 'rotation'>) => T {
  const made = shapes.map((): T[] => []);
  return ({ shape, rotation }) =>
    (made[shape][rotation] ??= make(turned(shapes[shape], rotations[rotation])));
}

function turned(
  box: FoundationShapeResponse,
  { x, y, z, w }: FoundationsResponse['rotations'][number],
): Turned {
  return {
    box,
    tilted: Math.abs(x) > Untilted || Math.abs(y) > Untilted,
    at: (a, b, up) =>
      rotate([x, y, z, w], {
        x: (a * box.sizeX) / 2,
        y: (b * box.sizeY) / 2,
        z: (up * box.height) / 2,
      }),
  };
}
