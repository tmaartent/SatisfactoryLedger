export const pickedColour = '#ffeb3b';

export const pickedPathColour = '#ffffff';

const palette = ['#26c6da', '#ffca28', '#9ccc65', '#f06292', '#9575cd'];

export function routeColours(runs: readonly { id: string }[]): ReadonlyMap<string, string> {
  return new Map(runs.map((run, index) => [run.id, palette[index % palette.length]]));
}
