import { FoundationsResponse } from '../../api/models/foundations-response';

const LevelWithTheTop = 5;

export function undersidesOfSlabs({
  pieces,
  shapes,
  slabTops,
}: FoundationsResponse): ReadonlyMap<number, number> {
  const undersides = new Map<number, number>();
  for (const { slab, shape, z } of pieces) {
    const { shape: kind, height } = shapes[shape];
    if (slab === null || kind !== 'flat') continue;
    if (Math.abs(z + height / 2 - slabTops[slab]) > LevelWithTheTop) continue;
    undersides.set(slab, Math.max(undersides.get(slab) ?? -Infinity, z - height / 2));
  }
  return undersides;
}
