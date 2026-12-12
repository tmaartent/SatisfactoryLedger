import { spanLine } from './track-span';

describe('spanLine: the piece of a track between two lengths along it', () => {
  const line: [number, number][] = [
    [0, 0],
    [0, 60],
    [40, 60],
  ];

  it('cuts the line at both lengths, within and across its points', () => {
    expect(spanLine(line, 100, 30, 80)).toEqual([
      [0, 30],
      [0, 60],
      [20, 60],
    ]);
  });

  it('keeps the whole line for the whole track', () => {
    expect(spanLine(line, 100, 0, 100)).toEqual(line);
  });

  it('measures by the track length, so a line sampled a little short still ends at its end', () => {
    expect(spanLine(line, 200, 100, 200)).toEqual([
      [0, 50],
      [0, 60],
      [40, 60],
    ]);
  });

  it('runs from the first length to the second, against the line when the first is further along', () => {
    expect(spanLine(line, 100, 80, 30)).toEqual([
      [20, 60],
      [0, 60],
      [0, 30],
    ]);
  });
});
