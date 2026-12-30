import {
  blockedMachines,
  factoriesInArea,
  factoryColour,
  machineOwners,
  outlineColours,
  slabColours,
} from './factory-outlines';

const factory = (factoryId: string, name: string, ...machines: string[]) => ({
  factoryId,
  name,
  machines: machines.map((id) => ({ id, owner: factoryId })),
});

describe('factories in the 3D view', () => {
  const plates = factory('f1', 'Iron plates', 'smelter', 'constructor');
  const rods = factory('f2', 'Iron rods', 'rod maker');

  describe('the machines that cannot be chosen (BR-W5)', () => {
    it("are every factory's machines when defining a new one", () => {
      expect([...blockedMachines(machineOwners([plates, rods]), null)].sort()).toEqual([
        'constructor',
        'rod maker',
        'smelter',
      ]);
    });

    it("are only the other factories' machines when editing one", () => {
      expect([...blockedMachines(machineOwners([plates, rods]), 'f1')]).toEqual(['rod maker']);
    });
  });

  it('give the slabs that belong to a factory its outline colour (BR-W15)', () => {
    const colours = slabColours([{ slabs: [4] }, { slabs: [] }, { slabs: [9, 2] }]);

    expect([...colours]).toEqual([
      [4, outlineColours[0]],
      [9, outlineColours[2]],
      [2, outlineColours[2]],
    ]);
  });

  describe('the owner of a machine (BR-W5)', () => {
    it('is the factory it is in', () => {
      const owners = machineOwners([plates, rods]);

      expect([owners.get('smelter')?.owner.name, owners.get('rod maker')?.owner.name]).toEqual([
        'Iron plates',
        'Iron rods',
      ]);
    });

    it('comes with the other factories that have the machine, by name', () => {
      const owned = (factoryId: string, name: string) => ({
        factoryId,
        name,
        machines: [{ id: 'smelter', owner: 'f1' }],
      });

      const smelter = machineOwners([
        owned('f1', 'Iron plates'),
        owned('f2', 'Smelting'),
        owned('f3', 'Alloys'),
      ]).get('smelter');

      expect(smelter?.alsoIn.map((f) => f.name)).toEqual(['Alloys', 'Smelting']);
    });

    it('is never guessed: a trace naming an owner that has no such machine is an error', () => {
      const plates = {
        ...factory('f1', 'Iron plates'),
        machines: [{ id: 'smelter', owner: 'gone' }],
      };

      expect(() => machineOwners([plates])).toThrow();
    });

    it('is none for a machine no factory has', () => {
      expect(machineOwners([plates]).get('assembler')).toBeUndefined();
    });

    it('is the oldest, as the trace says, for a machine stored in more than one factory from before a machine had one at most', () => {
      const smelting = factory('f3', 'Smelting', 'smelter');
      const plates = {
        ...factory('f1', 'Iron plates', 'smelter', 'constructor'),
        machines: [
          { id: 'smelter', owner: 'f3' },
          { id: 'constructor', owner: 'f1' },
        ],
      };

      const smelter = machineOwners([plates, smelting]).get('smelter');

      expect([smelter?.owner.name, smelter?.alsoIn.map((f) => f.name)]).toEqual([
        'Smelting',
        ['Iron plates'],
      ]);
    });
  });

  describe('the factories shown', () => {
    it('are those with a machine in the area', () => {
      expect(
        factoriesInArea([plates, rods], new Set(['constructor', 'belt'])).map((f) => f.name),
      ).toEqual(['Iron plates']);
    });

    it('are listed by name, whatever order the world has them in', () => {
      expect(
        factoriesInArea([rods, plates], new Set(['rod maker', 'smelter'])).map((f) => f.name),
      ).toEqual(['Iron plates', 'Iron rods']);
    });

    it('keep their colour when a factory is defined after them', () => {
      const later = factory('f9', 'Aluminium', 'blender');

      expect(
        factoriesInArea([plates, rods, later], new Set(['smelter', 'rod maker'])).map(
          (f) => f.colour,
        ),
      ).toEqual(
        factoriesInArea([plates, rods], new Set(['smelter', 'rod maker'])).map((f) => f.colour),
      );
    });

    it('keep their colour whichever area they are seen in', () => {
      const [colourOfRods] = factoriesInArea([plates, rods], new Set(['rod maker'])).map(
        (f) => f.colour,
      );

      expect(colourOfRods).toBe(outlineColours[1]);
    });

    it('share colours again when there are more factories than colours', () => {
      const many = outlineColours.map((_, i) => factory(`f${i}`, `F${i}`, `m${i}`));
      const extra = factory('extra', 'One more', 'm-extra');

      expect(factoriesInArea([...many, extra], new Set(['m-extra']))[0].colour).toBe(
        outlineColours[0],
      );
    });
  });

  describe('a factory highlighted on the map', () => {
    it('has the colour its machines are outlined in, in 3D', () => {
      expect(factoryColour([plates, rods], rods.factoryId)).toBe(
        factoriesInArea([plates, rods], new Set(['rod maker']))[0].colour,
      );
    });

    it('has none when the world has no such factory', () => {
      expect(factoryColour([plates, rods], 'gone')).toBeUndefined();
    });
  });
});
