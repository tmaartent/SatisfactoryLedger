export function pieceStarts(triangles: readonly number[]): number[] {
  const starts: number[] = [];
  let next = 0;
  for (const count of triangles) {
    starts.push(next);
    next += count;
  }
  return starts;
}

export function pieceAt(starts: readonly number[], triangle: number): number {
  let [low, high] = [0, starts.length - 1];
  while (low < high) {
    const middle = Math.ceil((low + high) / 2);
    if (starts[middle] <= triangle) low = middle;
    else high = middle - 1;
  }
  return low;
}
