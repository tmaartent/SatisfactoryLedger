type Point = [number, number];

const distance = (a: Point, b: Point) => Math.hypot(b[0] - a[0], b[1] - a[1]);

export function spanLine(line: Point[], lengthMetres: number, from: number, to: number): Point[] {
  if (line.length < 2 || lengthMetres <= 0) return line;
  if (from > to) return spanLine(line, lengthMetres, to, from).reverse();
  const along = [0];
  for (let i = 1; i < line.length; i++) along.push(along[i - 1] + distance(line[i - 1], line[i]));
  const scale = along[along.length - 1] / lengthMetres;
  const at = (metres: number): Point => {
    const target = metres * scale;
    const i = Math.max(
      1,
      along.findIndex((length) => length >= target),
    );
    const [a, b] = [line[i - 1], line[i]];
    const piece = along[i] - along[i - 1];
    const t = piece === 0 ? 0 : Math.min(1, Math.max(0, (target - along[i - 1]) / piece));
    return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
  };
  const inside = line.filter((_, i) => along[i] > from * scale && along[i] < to * scale);
  return [at(from), ...inside, at(to)];
}
