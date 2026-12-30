import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { StandingBuilding, whatIsShown } from './what-is-shown';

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
  return TestBed.runInInjectionContext(() => whatIsShown({ buildings: held }));
}

describe('What the height slider shows', () => {
  it('goes from the lowest feet to the highest, and shows everything until it is moved', () => {
    const { slider, drawn } = showing(smelter, building('high', 1950, 2400));

    expect(slider()).toEqual({ low: 0, high: 20, at: 20 });
    expect(drawn().ranges).toEqual([{ from: -Infinity, to: Infinity }]);
    expect(drawn().building(container)).toBe(true);
    expect(drawn().line(5000)).toBe(true);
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
    expect(drawn().line(0)).toBe(true);
    expect(drawn().line(100)).toBe(false);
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
