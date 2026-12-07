export function inAnyRing(
  point: { x: number; y: number },
  rings: readonly (readonly { x: number; y: number }[])[],
): boolean {
  return rings.some((ring) => {
    let inside = false;
    for (let j = 0, k = ring.length - 1; j < ring.length; k = j++) {
      const [a, b] = [ring[j], ring[k]];
      if (
        a.y > point.y !== b.y > point.y &&
        point.x < ((b.x - a.x) * (point.y - a.y)) / (b.y - a.y) + a.x
      )
        inside = !inside;
    }
    return inside;
  });
}
