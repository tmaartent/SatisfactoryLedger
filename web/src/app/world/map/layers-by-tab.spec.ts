import { signal } from '@angular/core';

import { Layer, layersByTab } from './layers-by-tab';

const layers: readonly Layer[] = [
  'buildings',
  'foundations',
  'belts',
  'pipes',
  'rails',
  'vehiclePaths',
  'flightLines',
];

function onTab(tab: string | undefined) {
  const openTab = signal(tab);
  const closed = signal(false);
  const hasSnapshot = signal(true);
  const highlightsAFactory = signal(false);
  const switchedOn = {
    rails: signal(true),
    vehiclePaths: signal(true),
    flightLines: signal(true),
  };
  const shown = layersByTab({ openTab, closed, hasSnapshot, highlightsAFactory, switchedOn });
  const those = (strength: string) => layers.filter((layer) => shown.strength(layer) === strength);
  return {
    ...shown,
    openTab,
    closed,
    hasSnapshot,
    highlightsAFactory,
    switchedOn,
    faded: () => those('faded'),
    hidden: () => those('hidden'),
  };
}

describe('layersByTab: the open tab decides what the map shows', () => {
  it.each([
    ['info', [], []],
    ['explanation', [], []],
    [undefined, [], []],
    ['trains', ['vehiclePaths', 'flightLines'], []],
    ['rail-design', ['vehiclePaths', 'flightLines'], []],
    ['vehicles', ['rails', 'flightLines'], []],
    ['path-design', ['rails', 'flightLines'], []],
    ['drones', ['rails', 'vehiclePaths'], []],
    ['factories', [], ['belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines']],
    ['arrangements', [], ['belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines']],
    [
      'pipe-design',
      [],
      ['buildings', 'foundations', 'belts', 'rails', 'vehiclePaths', 'flightLines'],
    ],
    ['nodes', [], ['buildings', 'belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines']],
    ['unused', ['belts', 'pipes'], ['rails', 'vehiclePaths', 'flightLines']],
    ['unknown', ['belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines'], []],
  ])('on the tab %s fades %j and hides %j', (tab, faded, hidden) => {
    const map = onTab(tab);

    expect([map.faded(), map.hidden()]).toEqual([faded, hidden]);
  });

  it('shows everything once the sidebar is closed, and with a tab the map of no snapshot has', () => {
    const map = onTab('pipe-design');

    map.closed.set(true);
    expect([map.faded(), map.hidden(), map.dimsThePicture()]).toEqual([[], [], false]);

    map.closed.set(false);
    map.hasSnapshot.set(false);
    expect([map.faded(), map.hidden(), map.dimsThePicture()]).toEqual([[], [], false]);
  });

  it('dims the map picture where lines are faded, and on Pipe design', () => {
    const map = onTab(undefined);
    const dimmed = [
      'info',
      'trains',
      'vehicles',
      'drones',
      'pipe-design',
      'rail-design',
      'path-design',
      'factories',
      'arrangements',
      'nodes',
      'unused',
      'unknown',
    ].filter((tab) => {
      map.openTab.set(tab);
      return map.dimsThePicture();
    });

    expect(dimmed).toEqual([
      'trains',
      'vehicles',
      'drones',
      'pipe-design',
      'rail-design',
      'path-design',
      'unused',
      'unknown',
    ]);
  });

  it("fades nothing while the tab's own layer is switched off", () => {
    const map = onTab('trains');

    map.switchedOn.rails.set(false);

    expect([map.faded(), map.hidden(), map.dimsThePicture()]).toEqual([[], ['rails'], false]);
  });

  it('hides a layer that is switched off where the tab would fade it, and fades the others still', () => {
    const map = onTab('trains');

    map.switchedOn.flightLines.set(false);

    expect([map.faded(), map.hidden()]).toEqual([['vehiclePaths'], ['flightLines']]);
  });

  it('offers the switch of a layer unless the tab hides that layer, also while it is switched off', () => {
    const map = onTab('trains');
    map.switchedOn.rails.set(false);
    expect(map.offersSwitch('rails')).toBe(true);

    map.openTab.set('unknown');
    expect(map.offersSwitch('rails')).toBe(true);

    map.openTab.set('factories');
    expect(map.offersSwitch('rails')).toBe(false);

    map.closed.set(true);
    expect(map.offersSwitch('rails')).toBe(true);
    expect(map.strength('rails')).toBe('hidden');
  });

  it('leaves a highlighted factory its own belts and pipes on Factories, and on no other tab that hides them', () => {
    const map = onTab('factories');
    expect(map.keepsTheLogisticsOfTheFactory()).toBe(false);
    map.highlightsAFactory.set(true);
    expect(map.keepsTheLogisticsOfTheFactory()).toBe(true);

    for (const tab of ['arrangements', 'nodes', 'info']) {
      map.openTab.set(tab);
      expect(map.keepsTheLogisticsOfTheFactory()).toBe(false);
    }
  });

  it('shows the resource nodes on their own tab, also once the sidebar is closed on it, and without a snapshot', () => {
    const map = onTab('nodes');
    expect(map.showsNodes()).toBe(true);
    map.closed.set(true);
    expect(map.showsNodes()).toBe(true);

    map.openTab.set('arrangements');
    expect(map.showsNodes()).toBe(false);
    map.hasSnapshot.set(false);
    expect(map.showsNodes()).toBe(true);
  });

  it('has the legend list what the tab shows, not what it fades or hides', () => {
    const map = onTab('unused');
    expect(layers.filter((layer) => map.inTheLegend(layer))).toEqual(['buildings', 'foundations']);

    map.openTab.set('factories');
    map.highlightsAFactory.set(true);
    expect(layers.filter((layer) => map.inTheLegend(layer))).toEqual([
      'buildings',
      'foundations',
      'belts',
      'pipes',
    ]);
  });

  it('lists a supply only under its own tab, while the sidebar is open', () => {
    const map = onTab(undefined);
    const listed = ['info', 'unused', 'unknown'].map((tab) => {
      map.openTab.set(tab);
      return map.listsSupply();
    });
    map.closed.set(true);

    expect([...listed, map.listsSupply()]).toEqual([null, 'unused', 'unknown', null]);
  });

  it('says in the legend what the square of the logistics stands for on the tab', () => {
    const map = onTab(undefined);
    const said = ['info', 'factories', 'pipe-design', 'nodes'].map((tab) => {
      map.openTab.set(tab);
      return map.logisticsInTheLegend();
    });

    expect(said).toEqual(['Splitter, lift, storage', 'Storage', 'Pump, junction, valve', null]);
  });

  it('keeps the legend of a layer that is switched off where the tab shows it', () => {
    const map = onTab('info');

    map.switchedOn.rails.set(false);

    expect(map.inTheLegend('rails')).toBe(true);
  });
});
