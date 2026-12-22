import { MapVehiclePath } from '../../api/models/map-vehicle-path';

export type PathKind = 'path' | 'legacy' | 'unused';

export interface PathLook {
  colour: string;
  dashes: string | null;
  hatched: boolean;
  showsWay: boolean;
  kind: PathKind;
}

export interface PathKey {
  key: PathKind | 'intersection';
  text: string;
  look: PathLook;
}

export interface PathLooks {
  readonly keys: readonly PathKey[];
  readonly legend: string;
  of(path: string): PathLook;
  network(path: string): string;
}

export const pathKeyColours = { path: '#d7ccc8', legacy: '#9575cd', unused: '#6d6560' };

const kindLooks: Record<PathKind, PathLook> = {
  path: { colour: pathKeyColours.path, dashes: null, hatched: false, showsWay: true, kind: 'path' },
  legacy: {
    colour: pathKeyColours.legacy,
    dashes: '6 4',
    hatched: false,
    showsWay: true,
    kind: 'legacy',
  },
  unused: {
    colour: pathKeyColours.unused,
    dashes: '4 4',
    hatched: false,
    showsWay: true,
    kind: 'unused',
  },
};

const keyTexts: Record<PathKey['key'], string> = {
  path: 'Vehicle path, with the way it runs',
  intersection: 'Intersection (hatched)',
  legacy: 'Legacy path (made from a route recorded before 1.2)',
  unused: 'Path on an unused vehicle path network (no vehicle stops on it)',
};

const kindOf = (path: MapVehiclePath): PathKind =>
  path.legacy ? 'legacy' : path.unused ? 'unused' : 'path';

const plural = (count: number, one: string, many = `${one}s`): string =>
  `${count} ${count === 1 ? one : many}`;

export function pathLooks(paths: readonly MapVehiclePath[]): PathLooks {
  const byId = new Map(paths.map((path) => [path.id, path]));
  const networks = Math.max(0, ...paths.map((path) => path.vehiclePathNetwork + 1));
  const unusedNetworks = new Set(
    paths.filter((path) => path.unused).map((path) => path.vehiclePathNetwork),
  ).size;
  const present = new Set<PathKey['key']>([
    ...paths.map(kindOf),
    ...(paths.some((path) => path.intersection) ? ['intersection' as const] : []),
  ]);
  const order: PathKey['key'][] = ['path', 'intersection', 'legacy', 'unused'];
  return {
    keys: order
      .filter((key) => present.has(key))
      .map((key) => ({
        key,
        text: keyTexts[key],
        look: key === 'intersection' ? { ...kindLooks.path, hatched: true } : kindLooks[key],
      })),
    legend:
      `${plural(paths.length, 'vehicle path')} in ${plural(networks, 'vehicle path network')}` +
      (unusedNetworks > 0 ? `, ${unusedNetworks} unused` : ''),
    of: (id) => {
      const path = byId.get(id);
      return path ? { ...kindLooks[kindOf(path)], hatched: path.intersection } : kindLooks.path;
    },
    network: (id) => {
      const path = byId.get(id);
      return path
        ? `Vehicle path network ${path.vehiclePathNetwork + 1} of ${networks}` +
            (path.unused ? ', unused: no vehicle stops on it' : '')
        : '';
    },
  };
}
