const palette = ['#26c6da', '#ffca28', '#9ccc65', '#f06292', '#9575cd', '#ff8a65'];

export function trainColours(trains: readonly { id: string }[]): ReadonlyMap<string, string> {
  return new Map(trains.map((train, index) => [train.id, palette[index % palette.length]]));
}
