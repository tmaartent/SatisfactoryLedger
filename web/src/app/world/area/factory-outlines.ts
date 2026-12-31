export interface TracedFactory {
  factoryId: string;
  name: string;
  machines: { id: string; owner: string }[];
}

export function ownPieces({
  machines,
  ownLogistics,
}: {
  machines: readonly { id: string }[];
  ownLogistics: readonly string[];
}): ReadonlySet<string> {
  return new Set([...machines.map(({ id }) => id), ...ownLogistics]);
}

export interface OutlinedFactory {
  factoryId: string;
  name: string;
  colour: string;
}

export const outlineColours = [
  '#ff4081',
  '#b388ff',
  '#18ffff',
  '#eeff41',
  '#ff9e80',
  '#f5f5f5',
  '#69f0ae',
  '#ea80fc',
];

const colourAt = (index: number) => outlineColours[index % outlineColours.length];

function outlined(
  factories: readonly TracedFactory[],
): (OutlinedFactory & Pick<TracedFactory, 'machines'>)[] {
  return factories.map((factory, i) => ({
    ...factory,
    colour: colourAt(i),
  }));
}

export interface MachineOwner {
  owner: OutlinedFactory;
  alsoIn: OutlinedFactory[];
}

export function machineOwners(factories: readonly TracedFactory[]): Map<string, MachineOwner> {
  const outlinedFactories = outlined(factories);
  const byId = new Map(
    outlinedFactories.map(({ machines: _, ...factory }) => [factory.factoryId, factory]),
  );
  const ownerOf = (machine: { id: string; owner: string }) => {
    const owner = byId.get(machine.owner);
    if (!owner)
      throw new Error(`The owner ${machine.owner} of ${machine.id} isn't among the factories`);
    return owner;
  };
  const owners = new Map<string, MachineOwner>();
  for (const { machines, ...factory } of outlinedFactories) {
    for (const machine of machines) {
      const owner = owners.get(machine.id) ?? { owner: ownerOf(machine), alsoIn: [] };
      if (factory.factoryId !== owner.owner.factoryId) owner.alsoIn.push(factory);
      owners.set(machine.id, owner);
    }
  }
  for (const { alsoIn } of owners.values()) alsoIn.sort(byName);
  return owners;
}

export function factoriesOf({ owner, alsoIn }: MachineOwner): OutlinedFactory[] {
  return [owner, ...alsoIn];
}

const byName = (one: { name: string }, other: { name: string }) =>
  one.name.localeCompare(other.name);

export function factoriesInArea(
  factories: readonly TracedFactory[],
  inArea: ReadonlySet<string>,
): OutlinedFactory[] {
  return outlined(factories)
    .filter((factory) => factory.machines.some((machine) => inArea.has(machine.id)))
    .map(({ machines: _, ...factory }) => factory)
    .sort(byName);
}

export function factoryColour(
  factories: readonly TracedFactory[],
  factoryId: string,
): string | undefined {
  return outlined(factories).find((factory) => factory.factoryId === factoryId)?.colour;
}

export function slabColours(
  factories: readonly { slabs: readonly number[] }[],
): ReadonlyMap<number, string> {
  return new Map(
    factories.flatMap(({ slabs }, index) =>
      slabs.map((slab): [number, string] => [slab, colourAt(index)]),
    ),
  );
}

export function blockedMachines(
  owners: ReadonlyMap<string, MachineOwner>,
  editing: string | null,
): Set<string> {
  return new Set(
    [...owners]
      .filter(([, owner]) => factoriesOf(owner).some((factory) => factory.factoryId !== editing))
      .map(([id]) => id),
  );
}
