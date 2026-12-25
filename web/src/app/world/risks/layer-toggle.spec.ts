import { signal } from '@angular/core';

import { Risk } from './design-listing';
import { layerToggle } from './layer-toggle';

const noFuel: Risk = { kind: 'noFuel', sitsAt: 'depot' };
const waiting: Risk = { kind: 'waiting', sitsAt: 'dock' };

const aLayer = () => {
  const lit = signal<{ risk: Risk } | null>(null);
  return { lit, shown: layerToggle(lit) };
};

describe('the toggle of a map layer with risks', () => {
  it('is on at first, and stays as the player sets it while no risk is lit', () => {
    const { shown } = aLayer();
    expect(shown()).toBe(true);

    shown.set(false);
    expect(shown()).toBe(false);
  });

  it('goes on for a lit risk and stays on once it is let go', () => {
    const { lit, shown } = aLayer();
    shown.set(false);

    lit.set({ risk: noFuel });
    expect(shown()).toBe(true);

    lit.set(null);
    expect(shown()).toBe(true);
  });

  it('can go off again with the risk still lit, until another one is', () => {
    const { lit, shown } = aLayer();
    lit.set({ risk: noFuel });
    shown.set(false);
    expect(shown()).toBe(false);

    lit.set({ risk: noFuel });
    expect(shown()).toBe(false);

    lit.set({ risk: waiting });
    expect(shown()).toBe(true);
  });

  it('stays off when a risk is let go', () => {
    const { lit, shown } = aLayer();
    lit.set({ risk: noFuel });
    shown.set(false);

    lit.set(null);
    expect(shown()).toBe(false);
  });
});
