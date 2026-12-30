import { CatalogFoundationShape } from '../../api/models/catalog-foundation-shape';
import { FoundationPieceResponse } from '../../api/models/foundation-piece-response';
import { FoundationsResponse } from '../../api/models/foundations-response';
import { FoundationsStatus } from '../../api/models/foundations-status';

const half = Math.SQRT1_2;
const turn = {
  none: { x: 0, y: 0, z: 0, w: 1 },
  quarter: { x: 0, y: 0, z: half, w: half },
  half: { x: 0, y: 0, z: 1, w: 0 },
  threeQuarters: { x: 0, y: 0, z: -half, w: half },
  upsideDown: { x: 1, y: 0, z: 0, w: 0 },
  tiltedDownTowardsX: { x: 0, y: Math.sin(Math.PI / 12), z: 0, w: Math.cos(Math.PI / 12) },
};

export interface Piece {
  of?: CatalogFoundationShape;
  size?: [number, number, number];
  at?: [number, number, number];
  turned?: keyof typeof turn;
  slab?: number | null;
}

export function answerWith(
  pieces: Piece[],
  { status = 'held', slabTops = [0] }: { status?: FoundationsStatus; slabTops?: number[] } = {},
): FoundationsResponse {
  return {
    status,
    slabTops: pieces.length === 0 ? [] : slabTops,
    shapes: pieces.map(({ of = 'flat', size: [sizeX, sizeY, height] = [800, 800, 100] }) => ({
      shape: of,
      sizeX,
      sizeY,
      height,
      rise: of === 'flat' ? 0 : height,
    })),
    rotations: pieces.map(({ turned = 'none' }) => turn[turned]),
    pieces: pieces.map(
      ({ at: [x, y, z] = [0, 0, 0], slab = 0 }, index): FoundationPieceResponse => ({
        shape: index,
        rotation: index,
        x,
        y,
        z,
        slab,
      }),
    ),
  };
}
