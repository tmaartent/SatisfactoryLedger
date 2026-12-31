import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { UnknownSupplyFinding } from '../../api/models/unknown-supply-finding';
import { UnusedSupplyFinding } from '../../api/models/unused-supply-finding';
import { removeMapWorkingAroundLeafletAnimations } from './leaflet-animations-workaround';
import { ViewAsked } from './map-view';
import { SupplyKind, supplyOnTheMap } from './supply-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletAnimations(map);
    container.remove();
  }
});

const metres = (x: number, y: number) => ({ x: x * 100, y: y * 100, z: 0 });

const miner = (
  id: string,
  x: number,
  delivered: number,
  offered: number,
  item = 'Desc_OreIron_C',
): UnusedSupplyFinding => ({
  id,
  className: 'Build_MinerMk3_C',
  item,
  delivered,
  offered,
  position: metres(x, 0),
  approximate: false,
});

const container = (
  id: string,
  x: number,
  stockMinutes: number | null,
  delivered: Record<string, number> = { Desc_Plastic_C: 60 },
): UnknownSupplyFinding => ({
  id,
  className: 'Build_StorageContainerMk1_C',
  confirmed: (stockMinutes ?? 0) >= 30,
  delivered,
  stockMinutes,
  position: metres(x, 0),
  approximate: false,
});

function onAMap(
  found: { unusedSupply?: UnusedSupplyFinding[]; unknownSupply?: UnknownSupplyFinding[] },
  listed: SupplyKind | null,
  zoom = -2,
  icon: string | null = '/i.png',
) {
  const element = document.createElement('div');
  document.body.append(element);
  const map = L.map(element, { crs: L.CRS.Simple, minZoom: -5, maxZoom: 3, zoomAnimation: false });
  maps.push(map);
  map.setView([0, 0], zoom);
  const analysis = signal<typeof found | undefined>(found);
  const tab = signal(listed);
  const chosen = signal<string | undefined>(undefined);
  const moves: ViewAsked[] = [];
  const supply = TestBed.runInInjectionContext(() =>
    supplyOnTheMap({
      analysis: () => {
        const answer = analysis();
        return answer && { unusedSupply: [], unknownSupply: [], ...answer };
      },
      listed: tab,
      chosen,
      choose: (id) => chosen.set(id),
      names: {
        item: (id) => `item ${id}`,
        building: (id) => `building ${id}`,
        icon: () => icon,
      },
      mapView: { highlight: (asked) => moves.push(asked) },
    }),
  );
  supply.attach(map);
  TestBed.tick();
  const icons = () => [...element.querySelectorAll<HTMLElement>('.supply-marker')];
  return {
    map,
    supply,
    analysis,
    tab,
    chosen,
    moves,
    icons,
    texts: () => icons().map((icon) => icon.textContent?.trim()),
    rings: () => icons().map((icon) => icon.style.getPropertyValue('--ring')),
    sizes: () => icons().map((icon) => parseInt(icon.style.getPropertyValue('--size'))),
    click: (at = 0) => {
      icons()[at].click();
      TestBed.tick();
    },
    zoomTo: (to: number) => {
      map.setZoom(to, { animate: false });
      TestBed.tick();
    },
  };
}

describe('the supply on the map', () => {
  it('draws only what the open tab lists', () => {
    const { icons, tab } = onAMap(
      { unusedSupply: [miner('m', 0, 0, 60)], unknownSupply: [container('c', 0, 40)] },
      null,
    );
    expect(icons()).toHaveLength(0);

    tab.set('unused');
    TestBed.tick();
    expect(icons().map((icon) => icon.ariaLabel ?? icon.getAttribute('aria-label'))).toEqual([
      'building Build_MinerMk3_C',
    ]);

    tab.set('unknown');
    TestBed.tick();
    expect(icons().map((icon) => icon.ariaLabel ?? icon.getAttribute('aria-label'))).toEqual([
      'building Build_StorageContainerMk1_C',
    ]);
  });

  it('draws the sources once the analysis is in', () => {
    const { icons, analysis } = onAMap({}, 'unused');
    analysis.set(undefined);
    TestBed.tick();
    expect(icons()).toHaveLength(0);

    analysis.set({ unusedSupply: [miner('m', 0, 0, 60)] });
    TestBed.tick();
    expect(icons()).toHaveLength(1);
  });

  it('leaves out a source with less than 0.1% left, and one without a place', () => {
    const { icons } = onAMap(
      {
        unusedSupply: [
          miner('nearly nothing', 0, 599.5, 600),
          miner('a little', 400, 599, 600),
          { ...miner('nowhere', 800, 0, 60), position: null },
        ],
      },
      'unused',
    );
    expect(icons()).toHaveLength(1);
  });

  it('makes the icon larger when more is left, with a ring for the part that is left', () => {
    const { sizes, rings } = onAMap(
      { unusedSupply: [miner('much', 0, 150, 600), miner('little', 400, 90, 120)] },
      'unused',
    );
    const [much, little] = sizes();
    expect(much).toBeGreaterThan(little);
    expect(rings()).toEqual([
      'conic-gradient(#ffca28 0% 75%, #546e7a 75% 100%)',
      'conic-gradient(#ffca28 0% 25%, #546e7a 25% 100%)',
    ]);
  });

  it('shows the initials of the item while the game icons are not imported', () => {
    const found = { unusedSupply: [miner('m', 0, 0, 60)] };
    expect(onAMap(found, 'unused').icons()[0].querySelector('.item img')).not.toBeNull();
    expect(onAMap(found, 'unused', -2, null).texts()).toEqual(['ID']);
  });

  it('lays the amount of a source over the icon south of it', () => {
    const north = { ...miner('north', 0, 0, 60), position: metres(0, -160) };
    const { icons } = onAMap({ unusedSupply: [north, miner('south', 0, 0, 50)] }, 'unused');
    const [above, below] = icons().map((icon) => Number(icon.parentElement?.style.zIndex));
    expect(above).toBeGreaterThan(below);
  });

  it('gives a source of unknown rate a ring by its stock', () => {
    const { rings } = onAMap(
      {
        unknownSupply: [container('a', 0, 30), container('b', 400, 29), container('c', 800, null)],
      },
      'unknown',
    );
    expect(rings()).toEqual([
      'conic-gradient(#66bb6a 0% 100%)',
      'conic-gradient(#ffa726 0% 100%)',
      'conic-gradient(#ef5350 0% 100%)',
    ]);
  });

  it('shows the item a source gives the most of', () => {
    const { map } = onAMap(
      { unknownSupply: [container('a', 0, 40, { Desc_Wire_C: 5, Desc_Plastic_C: 50 })] },
      'unknown',
    );
    let text = '';
    map.eachLayer((layer) => {
      if (layer instanceof L.Marker) text = String(layer.getTooltip()?.getContent());
    });
    expect(text.indexOf('item Desc_Plastic_C')).toBeGreaterThan(-1);
    expect(text.indexOf('item Desc_Plastic_C')).toBeLessThan(text.indexOf('item Desc_Wire_C'));
  });

  it('writes the amount beside a single source only when zoomed in', () => {
    const { texts, zoomTo } = onAMap({ unusedSupply: [miner('m', 0, 20, 60)] }, 'unused');
    expect(texts()).toEqual(['']);

    zoomTo(0);
    expect(texts()).toEqual(['40/min']);
  });

  it('merges the icons of one item that would overlap, with their number and total', () => {
    const { texts, rings, zoomTo } = onAMap(
      { unusedSupply: [miner('a', 0, 20, 60), miner('b', 100, 0, 40), miner('c', 1000, 0, 10)] },
      'unused',
    );
    expect(texts()).toEqual(['2 × · 80/min', '']);
    expect(rings()[0]).toBe('conic-gradient(#ffca28 0% 80%, #546e7a 80% 100%)');

    zoomTo(0);
    expect(texts()).toEqual(['40/min', '40/min', '10/min']);
  });

  it('keeps overlapping icons of different items apart', () => {
    const { icons } = onAMap(
      { unusedSupply: [miner('a', 0, 0, 60), miner('b', 10, 0, 60, 'Desc_Coal_C')] },
      'unused',
    );
    expect(icons()).toHaveLength(2);
  });

  it('puts the icon of another item in the same place below the first, clear of its amount', () => {
    const { icons } = onAMap(
      { unusedSupply: [miner('a', 0, 0, 60), miner('b', 0, 0, 50, 'Desc_Coal_C')] },
      'unused',
      3,
    );
    const down = icons().map((icon) => icon.parentElement?.style.marginTop);
    expect(down).toEqual(['0px', '56px']);
  });

  it('splits the ring of merged sources of unknown rate by how many have which stock', () => {
    const { rings } = onAMap(
      { unknownSupply: [container('a', 0, 40), container('b', 10, null)] },
      'unknown',
    );
    expect(rings()).toEqual(['conic-gradient(#66bb6a 0% 50%, #ef5350 50% 100%)']);
  });

  it('chooses a single source on a click', () => {
    const { click, chosen, moves } = onAMap({ unusedSupply: [miner('m', 0, 0, 60)] }, 'unused');
    click();
    expect(chosen()).toBe('m');
    expect(moves).toHaveLength(0);
  });

  it('zooms in on merged sources on a click', () => {
    const { click, chosen, moves } = onAMap(
      { unusedSupply: [miner('a', 0, 0, 60), miner('b', 100, 0, 60)] },
      'unused',
    );
    click();
    expect(chosen()).toBeUndefined();
    expect(moves.map(({ bounds }) => bounds.toBBoxString())).toEqual(['0,0,100,0']);
  });

  it('chooses merged sources one after another when no zoom takes them apart', () => {
    const { click, chosen, moves } = onAMap(
      { unusedSupply: [miner('below', 0, 0, 60), miner('above', 0, 0, 50)] },
      'unused',
    );
    const clicked = [1, 2, 3].map(() => {
      click();
      return chosen();
    });
    expect(clicked).toEqual(['below', 'above', 'below']);
    expect(moves).toHaveLength(0);
  });

  it('says in the legend what the rings of the open tab mean', () => {
    const { supply, tab } = onAMap({}, 'unused');
    const labels = () => supply.legend().map(({ label }) => label);
    expect(labels()).toEqual(['Left over', 'Taken']);

    tab.set('unknown');
    expect(labels()).toEqual([
      'Stock for 30 minutes or more',
      'Stock for less than 30 minutes',
      'Stock not known',
    ]);

    tab.set(null);
    expect(labels()).toEqual([]);
  });

  it('lists the unused supply with the most left first', () => {
    const { supply } = onAMap(
      { unusedSupply: [miner('little', 0, 0, 10), miner('much', 0, 0, 90)] },
      null,
    );
    expect(supply.unused().map(({ id }) => id)).toEqual(['much', 'little']);
  });
});
