import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import {
  FactoryFromAbove,
  FactoryWithFloors,
  Shown,
  StandingBuilding,
  whatIsShown,
  whatIsShownFromAbove,
} from './what-is-shown';

const building = (id: string, z: number, top: number): StandingBuilding => ({
  id,
  position: { x: 0, y: 0, z },
  top,
});
const smelter = building('smelter', 0, 900);
const constructor = building('constructor', 0, 800);
const container = building('container', 2000, 2400);

function showing(...buildings: StandingBuilding[]) {
  const held = signal<readonly StandingBuilding[]>(buildings);
  return TestBed.runInInjectionContext(() =>
    whatIsShown({
      buildings: held,
      factory: () => undefined,
      undersideOf: () => undefined,
    }),
  );
}

describe('What the height slider shows', () => {
  it('goes from the lowest feet to the highest, and shows everything until it is moved', () => {
    const { slider, drawn } = showing(smelter, building('high', 1950, 2400));

    expect(slider()).toEqual({ low: 0, high: 20, at: 20 });
    expect(drawn().ranges).toEqual([{ from: -Infinity, to: Infinity }]);
    expect(drawn().building(container)).toBe(true);
    expect(drawn().line({ lowest: 5000, highest: 5000 })).toBe(true);
  });

  it('is not there where all buildings stand at one height', () => {
    expect(showing(smelter, constructor).slider()).toBeNull();
    expect(showing().slider()).toBeNull();
  });

  it('is what stands no higher than the slider, cut at the highest top among it', () => {
    const { cutAt, drawn, slider } = showing(smelter, constructor, container);

    cutAt(0);

    expect(slider()?.at).toBe(0);
    expect(drawn().building(smelter)).toBe(true);
    expect(drawn().building(container)).toBe(false);
    expect(drawn().line({ lowest: 0, highest: 0 })).toBe(true);
    expect(drawn().line({ lowest: 100, highest: 100 })).toBe(false);
    expect(drawn().slab({ slab: 0, top: 5000 })).toBe('cut');
    expect(drawn().ranges).toEqual([{ from: -Infinity, to: 900 }]);
  });

  it('is cut at the slider itself when no building is left under it', () => {
    const { cutAt, drawn } = showing(smelter, container);

    cutAt(-3);

    expect(drawn().ranges).toEqual([{ from: -Infinity, to: -300 }]);
  });

  it('is everything again with the slider at its end', () => {
    const { cutAt, drawn, slider } = showing(smelter, container);
    cutAt(0);

    cutAt(20);

    expect(slider()?.at).toBe(20);
    expect(drawn().building(container)).toBe(true);
    expect(drawn().ranges).toEqual([{ from: -Infinity, to: Infinity }]);
  });
});

const threeFloorsAndARoof: FactoryWithFloors = {
  floors: [
    { number: 1, height: 100, slabs: [0], buildings: ['smelter'] },
    { number: 2, height: 1300, slabs: [3, 4], buildings: ['raised', 'poking out'] },
    { number: 3, height: 2500, slabs: [6], buildings: ['container'] },
  ],
  roof: { height: 3700, slabs: [8] },
};

const thicknesses: Record<number, number> = { 0: 100, 3: 100, 4: 500, 6: 400, 8: 100 };
const tops: Record<number, number> = { 0: 100, 3: 1300, 4: 1800, 6: 2500, 8: 3700 };

function inThePanel(first: FactoryWithFloors | undefined = threeFloorsAndARoof) {
  const factory = signal<FactoryWithFloors | undefined>(first);
  const undersides = signal(true);
  const shown = TestBed.runInInjectionContext(() =>
    whatIsShown({
      buildings: () => [smelter, building('high', 2500, 3000)],
      factory,
      undersideOf: (slab) => (undersides() ? tops[slab] - thicknesses[slab] : undefined),
    }),
  );
  return { ...shown, factory, undersides };
}

const stands = (shown: Shown, id: string, z: number) =>
  shown.building({ id, position: { x: 0, y: 0, z } });

describe('What the lift panel of a factory shows (BR-W16)', () => {
  it('has a stop for each floor from the bottom up with its number and height, and one for the roof', () => {
    const { stops, slider } = inThePanel();

    expect(stops().map(({ name, label, metres }) => [name, label, metres])).toEqual([
      ['1', 'Floor 1', 1],
      ['2', 'Floor 2', 13],
      ['3', 'Floor 3', 25],
      ['Roof', 'Roof', 37],
    ]);
    expect(slider()).toBeNull();
  });

  it('has no stop for the roof of a factory without one', () => {
    const { stops } = inThePanel({ ...threeFloorsAndARoof, roof: null });

    expect(stops().map(({ name }) => name)).toEqual(['1', '2', '3']);
  });

  it('leaves the height slider to a view without floors: of no factory, or before the floors are in', () => {
    const { stops, slider, factory } = inThePanel({ floors: [], roof: null });
    expect(stops()).toEqual([]);
    expect(slider()).toEqual({ low: 0, high: 25, at: 25 });

    factory.set(undefined);
    expect(stops()).toEqual([]);
    expect(slider()).not.toBeNull();
  });

  it('starts at everything, shows one floor on a press, and everything again on All', () => {
    const { stops, drawn, showOnly, showAll } = inThePanel();
    const on = () => stops().map(({ shown }) => shown);
    expect(on()).toEqual([true, true, true, true]);

    showOnly(stops()[1]);
    expect(on()).toEqual([false, true, false, false]);
    expect(stands(drawn(), 'smelter', 100)).toBe(false);

    showAll();
    expect(on()).toEqual([true, true, true, true]);
    expect(stands(drawn(), 'smelter', 100)).toBe(true);
    expect(drawn().ranges).toEqual([{ from: -Infinity, to: Infinity }]);
  });

  it('starts at everything again with another factory', () => {
    const { stops, showOnly, factory } = inThePanel();
    showOnly(stops()[1]);

    factory.set({ ...threeFloorsAndARoof });

    expect(stops().every(({ shown }) => shown)).toBe(true);
  });

  it('keeps the floor chosen when the foundations come in after it', () => {
    const { stops, showOnly, undersides, drawn } = inThePanel();
    undersides.set(false);
    showOnly(stops()[1]);
    expect(drawn().ranges).toEqual([{ from: 1300, to: 2500 }]);

    undersides.set(true);

    expect(drawn().ranges).toEqual([{ from: 1200, to: 2100 }]);
  });

  it("shows a building of the factory whole with the floor it's on, however high it stands", () => {
    const { stops, drawn, showOnly } = inThePanel();

    showOnly(stops()[1]);

    expect(stands(drawn(), 'raised', 2600)).toBe(true);
    expect(stands(drawn(), 'container', 1300)).toBe(false);
  });

  it('shows a building of others by the height of its feet, up to 5 cm below a floor, all under floor 2 with floor 1', () => {
    const { stops, drawn, showOnly } = inThePanel();
    const showsAt = (...heights: number[]) => heights.map((z) => stands(drawn(), 'other', z));

    showOnly(stops()[0]);
    expect(showsAt(-900, 100, 1294, 1296)).toEqual([true, true, true, false]);
    showOnly(stops()[1]);
    expect(showsAt(1294, 1296, 2494, 2500)).toEqual([false, true, true, false]);
    showOnly(stops()[3]);
    expect(showsAt(2500, 3700, 9000)).toEqual([false, true, true]);
  });

  it('shows the slabs of a floor whole with it, a raised platform or an empty slab included, and the roof on its own', () => {
    const { stops, drawn, showOnly } = inThePanel();
    const slabs = () =>
      [0, 3, 4, 6, 8].filter((slab) => drawn().slab({ slab, top: tops[slab] }) === 'whole');

    showOnly(stops()[1]);
    expect(slabs()).toEqual([3, 4]);
    showOnly(stops()[3]);
    expect(slabs()).toEqual([8]);
    expect(drawn().slab({ slab: 6, top: 2500 })).toBe('hidden');
  });

  it('shows a slab of no floor by the height of its top, and cuts foundations without a slab', () => {
    const { stops, drawn, showOnly } = inThePanel();

    showOnly(stops()[1]);

    expect(drawn().slab({ slab: 20, top: 1300 })).toBe('whole');
    expect(drawn().slab({ slab: 21, top: 2500 })).toBe('hidden');
    expect(drawn().slab({ slab: null, top: null })).toBe('cut');
  });

  it('cuts lines at the underside of its floor and of the next one, with no edge below floor 1 or above the last', () => {
    const { stops, drawn, showOnly } = inThePanel();
    const rangesAt = (index: number) => {
      showOnly(stops()[index]);
      return drawn().ranges;
    };

    expect(rangesAt(0)).toEqual([{ from: -Infinity, to: 1200 }]);
    expect(rangesAt(1)).toEqual([{ from: 1200, to: 2100 }]);
    expect(rangesAt(2)).toEqual([{ from: 2100, to: 3600 }]);
    expect(rangesAt(3)).toEqual([{ from: 3600, to: Infinity }]);
    expect(drawn().line({ lowest: -5000, highest: -5000 })).toBe(false);
  });

  it('holds for what is picked or lit up too, which the height slider leaves alone', () => {
    const { stops, lit, showOnly } = inThePanel();
    showOnly(stops()[1]);
    expect(stands(lit(), 'smelter', 100)).toBe(false);
    expect(lit().ranges).toEqual([{ from: 1200, to: 2100 }]);
    expect(lit().at(100)).toBe(false);
    expect(lit().at(1500)).toBe(true);

    const cut = showing(smelter, container);
    cut.cutAt(0);
    expect(cut.lit().building(container)).toBe(true);
    expect(cut.lit().ranges).toEqual([{ from: -Infinity, to: Infinity }]);
  });
});

describe('Several floors at once in the lift panel (BR-W16)', () => {
  const on = ({ stops }: ReturnType<typeof inThePanel>) =>
    stops()
      .filter(({ shown }) => shown)
      .map(({ name }) => name);
  const named = ({ stops }: ReturnType<typeof inThePanel>, name: string) =>
    stops().find((stop) => stop.name === name)!;
  const fourFloors: FactoryWithFloors = {
    floors: [100, 1300, 2500, 3700].map((height, index) => ({
      number: index + 1,
      height,
      slabs: [],
      buildings: [],
    })),
    roof: { height: 4900, slabs: [] },
  };

  it('adds the floors up to one, from below and from above', () => {
    const panel = inThePanel(fourFloors);
    panel.showOnly(named(panel, '1'));
    panel.add(named(panel, '3'));
    expect(on(panel)).toEqual(['1', '2', '3']);

    panel.showOnly(named(panel, '4'));
    panel.add(named(panel, '2'));
    expect(on(panel)).toEqual(['2', '3', '4']);
  });

  it('hides one, also in the middle, and brings only that one back', () => {
    const panel = inThePanel(fourFloors);

    panel.hide(named(panel, '2'));
    panel.hide(named(panel, '3'));
    expect(on(panel)).toEqual(['1', '4', 'Roof']);

    panel.add(named(panel, '3'));
    expect(on(panel)).toEqual(['1', '3', '4', 'Roof']);
  });

  it('takes the roof off and puts it back on, whatever floors are shown', () => {
    const panel = inThePanel(fourFloors);
    panel.hide(named(panel, 'Roof'));
    expect(on(panel)).toEqual(['1', '2', '3', '4']);

    panel.showOnly(named(panel, '1'));
    panel.add(named(panel, 'Roof'));
    expect(on(panel)).toEqual(['1', 'Roof']);

    panel.showOnly(named(panel, 'Roof'));
    panel.add(named(panel, '2'));
    expect(on(panel)).toEqual(['2', 'Roof']);
  });

  it('keeps the last floor shown, and the roof when it is all there is', () => {
    const panel = inThePanel(fourFloors);
    const canHide = () =>
      panel
        .stops()
        .filter((stop) => stop.canHide)
        .map(({ name }) => name);
    expect(canHide()).toEqual(['1', '2', '3', '4', 'Roof']);

    panel.showOnly(named(panel, '2'));
    panel.add(named(panel, 'Roof'));
    expect(canHide()).toEqual(['Roof']);
    panel.hide(named(panel, '2'));
    expect(on(panel)).toEqual(['2', 'Roof']);

    panel.showOnly(named(panel, 'Roof'));
    expect(canHide()).toEqual([]);
    panel.hide(named(panel, 'Roof'));
    expect(on(panel)).toEqual(['Roof']);
  });

  it('picks the floors between two, whichever comes first', () => {
    const panel = inThePanel(fourFloors);

    panel.showBetween(named(panel, '3'), named(panel, '2'));
    expect(on(panel)).toEqual(['2', '3']);
    panel.showBetween(named(panel, '3'), named(panel, 'Roof'));
    expect(on(panel)).toEqual(['3', '4', 'Roof']);
  });

  it('cuts lines at every edge beside a hidden middle floor, and as one range where floors meet', () => {
    const panel = inThePanel();
    panel.hide(named(panel, '2'));
    expect(panel.drawn().ranges).toEqual([
      { from: -Infinity, to: 1200 },
      { from: 2100, to: Infinity },
    ]);

    panel.hide(named(panel, 'Roof'));
    expect(panel.drawn().ranges).toEqual([
      { from: -Infinity, to: 1200 },
      { from: 2100, to: 3600 },
    ]);
  });

  it('shows a line when any part of it is in a range', () => {
    const panel = inThePanel();
    panel.hide(named(panel, '2'));
    const shows = (lowest: number, highest: number) => panel.lit().line({ lowest, highest });

    expect(shows(200, 300)).toBe(true);
    expect(shows(1300, 2000)).toBe(false);
    expect(shows(1300, 2600)).toBe(true);
    expect(shows(200, 3000)).toBe(true);
  });

  it('shows the buildings of others and the slabs of no floor in every range', () => {
    const panel = inThePanel();
    panel.hide(named(panel, '2'));

    const heights = [100, 1300, 2500, 3700];
    expect(heights.map((z) => stands(panel.drawn(), 'other', z))).toEqual([
      true,
      false,
      true,
      true,
    ]);
    expect(heights.map((top) => panel.drawn().slab({ slab: 20, top }))).toEqual([
      'whole',
      'hidden',
      'whole',
      'whole',
    ]);
  });

  it('is everything again once each floor and the roof are back', () => {
    const panel = inThePanel();
    panel.hide(named(panel, '2'));
    panel.add(named(panel, '2'));

    expect(panel.drawn().slab({ slab: null, top: null })).toBe('whole');
  });
});

describe('A floor of a factory seen from above, on the map (BR-W16)', () => {
  const ownSlabs = [3, 4, 6, 8];
  const fromAbove = () => {
    const factory = signal<FactoryFromAbove | undefined>({
      ...threeFloorsAndARoof,
      slabs: ownSlabs,
      machines: ['smelter', 'raised', 'poking out'].map((id) => ({ id })),
      ownLogistics: ['container', 'pump', 'lift'],
    });
    const panel = TestBed.runInInjectionContext(() =>
      whatIsShownFromAbove({ factory, undersideOf: (slab) => tops[slab] - thicknesses[slab] }),
    );
    const only = (name: string) =>
      panel.showOnly(panel.stops().find((stop) => stop.name === name)!);
    const has = (id: string, z: number) =>
      panel.fromAbove().building({ id, position: { x: 0, y: 0, z } });
    const heightsOf = (id: string, ...heights: number[]) => {
      const parts = panel.fromAbove().partsOf(id, () => heights.map((z) => ({ x: z, y: 0, z })));
      return parts === 'whole' ? parts : parts.map((part) => part.map(({ z }) => z));
    };
    return { ...panel, factory, only, has, heightsOf };
  };

  it('hides only what is its own on the other floors, and leaves the rest of the world', () => {
    const { only, has } = fromAbove();
    only('2');

    expect(has('raised', 1300)).toBe(true);
    expect(has('smelter', 100)).toBe(false);
    expect(has('container', 2500)).toBe(false);
    expect(has('pump', 200)).toBe(false);
    expect(has('pump', 1400)).toBe(true);
    expect(has('machine of another', 100)).toBe(true);
  });

  it('hides its slabs of the other floors, never the ground slab, a slab of another or one without a number', () => {
    const { only, fromAbove: shown } = fromAbove();
    only('2');

    const isShown = (slab: number | null, top: number) => shown().slab({ slab, top });
    expect(Object.entries(tops).filter(([slab, top]) => isShown(Number(slab), top))).toEqual([
      ['0', 100],
      ['3', 1300],
      ['4', 1800],
    ]);
    expect(isShown(20, 2500)).toBe(true);
    expect(isShown(null, 2500)).toBe(true);
  });

  it('leaves of its own lines the parts between the edges of the floor, and lines shared with others whole', () => {
    const { only, heightsOf } = fromAbove();
    only('2');

    expect(heightsOf('shared belt', 100, 3000)).toBe('whole');
    expect(heightsOf('lift', 200, 3000)).toEqual([[1200, 2100]]);
    expect(heightsOf('lift', 200, 1500, 1600, 200)).toEqual([[1200, 1500, 1600, 1200]]);
    expect(heightsOf('lift', 1500, 3000, 3000, 1500)).toEqual([
      [1500, 2100],
      [2100, 1500],
    ]);
    expect(heightsOf('lift', 200, 200)).toEqual([]);
    expect(heightsOf('lift', 1300, 1300)).toEqual([[1300, 1300]]);
  });

  it('shows everything at first, on All, and with another factory or none', () => {
    const { only, has, heightsOf, showAll, factory, stops } = fromAbove();
    expect(has('smelter', 100)).toBe(true);
    expect(heightsOf('lift', 200, 3000)).toBe('whole');

    only('2');
    showAll();
    expect(has('smelter', 100)).toBe(true);

    only('2');
    factory.update((before) => before && { ...before });
    expect(has('smelter', 100)).toBe(true);

    only('2');
    factory.set(undefined);
    expect(stops()).toEqual([]);
    expect(has('smelter', 100)).toBe(true);
  });
});
