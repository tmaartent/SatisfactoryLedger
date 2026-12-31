import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { ScreenBox } from '../seen-part';
import { MapExtent } from './hold-to-extent';
import { mapView, ViewAsked, ViewRequest, ViewableMap } from './map-view';

const everything = L.latLngBounds([0, 0], [100, 100]);
const factory = L.latLngBounds([10, 10], [20, 20]);
const building = L.latLngBounds([5, 5], [5, 5]);
const route = L.latLngBounds([50, 50], [60, 60]);
const wholeScreen: ScreenBox = { left: 0, top: 0, right: 800, bottom: 600 };

const theLinkedBuilding: ViewRequest = {
  what: 'building-1',
  view: { bounds: building, margin: 0, maxZoom: 1 },
};
const theFactory: ViewRequest = {
  what: 'factory-1',
  view: { bounds: factory, margin: 48, maxZoom: 1 },
};
const notFoundYet = (asked: ViewRequest): ViewRequest => ({ ...asked, view: null });

function aMap() {
  const listeners: { type: string; once: boolean; fn: () => void }[] = [];
  const map = {
    _animatingZoom: false,
    _stop: vi.fn(),
    setView: vi.fn(),
    fitBounds: vi.fn<ViewableMap['fitBounds']>(),
    invalidateSize: vi.fn(),
    remove: vi.fn(),
    getSize: () => ({ x: 800, y: 600 }),
    getBoundsZoom: () => -2,
    getZoom: vi.fn(() => 0),
    setZoom: vi.fn<ViewableMap['setZoom']>(),
    setMinZoom: vi.fn(),
    panInsideBounds: vi.fn(),
    setMaxBounds: vi.fn<ViewableMap['setMaxBounds']>(),
    on: (type: string, fn: () => void) => listeners.push({ type, once: false, fn }),
    once: (type: string, fn: () => void) => listeners.push({ type, once: true, fn }),
  };
  const fire = (type: string) => {
    for (const listener of listeners.filter((each) => each.type === type)) {
      if (listener.once) listeners.splice(listeners.indexOf(listener), 1);
      listener.fn();
    }
  };
  const fitted = () => map.fitBounds.mock.calls.map(([bounds]) => bounds);
  return { map, fire, fitted };
}

function whatIsAsked(seen = wholeScreen) {
  const asked = {
    link: signal<ViewRequest | null>(null),
    highlight: signal<ViewRequest | null>(null),
    everything: signal<ViewAsked | null>(null),
  };
  const extent = signal<MapExtent | null>(null);
  const seenPart = signal(seen);
  const uncover = vi.fn();
  const view = TestBed.runInInjectionContext(() =>
    mapView({
      link: asked.link,
      highlight: asked.highlight,
      everything: asked.everything,
      extent,
      leastZoomWithoutExtent: -4,
      seen: seenPart,
      uncover,
      size: () => ({ width: 800, height: 600 }),
    }),
  );
  return { view, asked, extent, seenPart, uncover };
}

function aView(seen = wholeScreen) {
  const asking = whatIsAsked(seen);
  const { map, fire, fitted } = aMap();
  asking.view.attach(map);
  TestBed.tick();
  return { ...asking, map, fire, fitted };
}

const settle = () => TestBed.tick();
const nextFrame = () => new Promise((done) => requestAnimationFrame(done));

describe("the map's view", () => {
  it('opens on everything in the world once the world is there', () => {
    const { asked, map } = aView();

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();

    expect(map.fitBounds).toHaveBeenCalledExactlyOnceWith(everything, {
      paddingTopLeft: [24, 24],
      paddingBottomRight: [24, 24],
      maxZoom: undefined,
    });
  });

  it('opens on the building of the link rather than on everything, when both are there at once', () => {
    const { asked, fitted } = aView();

    asked.everything.set({ bounds: everything, margin: 24 });
    asked.highlight.set(theFactory);
    asked.link.set(theLinkedBuilding);
    settle();

    expect(fitted()).toEqual([building]);
  });

  it('opens on the highlighted factory rather than on everything, when both are there at once', () => {
    const { asked, fitted } = aView();

    asked.everything.set({ bounds: everything, margin: 24 });
    asked.highlight.set(theFactory);
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('shows the factory of the link once the factories arrive after the world', () => {
    const { asked, fitted } = aView();
    asked.everything.set({ bounds: everything, margin: 24 });
    settle();

    asked.highlight.set(theFactory);
    settle();

    expect(fitted()).toEqual([everything, factory]);
  });

  it('opens on everything only once, and never after something else was shown', () => {
    const { asked, fitted } = aView();
    asked.link.set(theLinkedBuilding);
    settle();

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();
    asked.everything.set({ bounds: route, margin: 24 });
    settle();

    expect(fitted()).toEqual([building]);
  });

  it('stays where it is when what it shows is only worked out again', () => {
    const { asked, fitted } = aView();
    asked.highlight.set(theFactory);
    settle();

    asked.highlight.set({
      ...theFactory,
      view: { bounds: L.latLngBounds([10, 10], [20, 20]), margin: 48, maxZoom: 1 },
    });
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('shows the same place again when it is asked for again', () => {
    const { asked, fitted } = aView();
    asked.link.set(theLinkedBuilding);
    settle();

    asked.link.set({ ...theLinkedBuilding, what: 'building-1, clicked again' });
    settle();

    expect(fitted()).toEqual([building, building]);
  });

  it("stays on the link's building when the link's factory is found after it", () => {
    const { asked, fitted } = aView();
    asked.link.set(theLinkedBuilding);
    asked.highlight.set(notFoundYet(theFactory));
    settle();

    asked.highlight.set(theFactory);
    settle();

    expect(fitted()).toEqual([building]);
  });

  it("goes on to the link's building when the link's factory is found before it", () => {
    const { asked, fitted } = aView();
    asked.link.set(notFoundYet(theLinkedBuilding));
    asked.highlight.set(theFactory);
    settle();

    asked.link.set(theLinkedBuilding);
    settle();

    expect(fitted()).toEqual([factory, building]);
  });

  it('shows a factory chosen after the link was followed', () => {
    const { asked, fitted } = aView();
    asked.link.set(theLinkedBuilding);
    settle();

    asked.highlight.set(theFactory);
    settle();

    expect(fitted()).toEqual([building, factory]);
  });

  it("stays on a factory chosen while the link's building was still being looked for", () => {
    const { asked, fitted } = aView();
    asked.link.set(notFoundYet(theLinkedBuilding));
    settle();
    asked.highlight.set(theFactory);
    settle();

    asked.link.set(theLinkedBuilding);
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('stays as close as the player is on a linked building, and comes closer from further away', () => {
    const { asked, map } = aView();
    const zoomFor = (what: string, zoom: number) => {
      map.getZoom.mockReturnValue(zoom);
      asked.link.set({
        what,
        view: { bounds: building, margin: 0, maxZoom: 1, keepsACloserZoom: true },
      });
      settle();
      return map.fitBounds.mock.lastCall?.[1].maxZoom;
    };

    expect([zoomFor('one', 3), zoomFor('other', -2)]).toEqual([3, 1]);
  });

  it('stays on a train chosen before the world was there', () => {
    const { view, asked, fitted } = aView();
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();

    expect(fitted()).toEqual([route]);
  });

  it.each(['dragstart', 'zoomstart'])(
    'stays where the player moved it (%s) when what was asked for before that is found',
    (move) => {
      const { asked, fire, fitted } = aView();
      asked.link.set(notFoundYet(theLinkedBuilding));
      asked.highlight.set(notFoundYet(theFactory));
      settle();

      fire(move);
      asked.link.set(theLinkedBuilding);
      asked.highlight.set(theFactory);
      asked.everything.set({ bounds: everything, margin: 24 });
      settle();

      expect(fitted()).toEqual([]);
    },
  );

  it('shows a factory chosen after the player moved it', () => {
    const { asked, fire, fitted } = aView();
    fire('dragstart');

    asked.highlight.set(theFactory);
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('shows a highlight the rails or the vehicles ask for at once', () => {
    const { view, map } = aView();

    view.highlight({ bounds: route, margin: 48, maxZoom: 3 });

    expect(map.fitBounds).toHaveBeenCalledExactlyOnceWith(route, {
      paddingTopLeft: [48, 48],
      paddingBottomRight: [48, 48],
      maxZoom: 3,
    });
  });

  it('uncovers the map for a link and for a highlight, but not for everything or for a view it shows again', () => {
    const { view, asked, seenPart, uncover } = aView();

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();
    expect(uncover).not.toHaveBeenCalled();

    asked.link.set(theLinkedBuilding);
    settle();
    expect(uncover).toHaveBeenCalledTimes(1);

    asked.highlight.set(theFactory);
    settle();
    expect(uncover).toHaveBeenCalledTimes(2);

    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });
    expect(uncover).toHaveBeenCalledTimes(3);

    seenPart.set({ left: 0, top: 0, right: 800, bottom: 250 });
    settle();
    expect(uncover).toHaveBeenCalledTimes(3);
  });

  it('keeps clear of the sides the sidebar covers', () => {
    const { view, map } = aView({ left: 0, top: 0, right: 500, bottom: 600 });

    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    expect(map.fitBounds).toHaveBeenCalledWith(route, {
      paddingTopLeft: [48, 48],
      paddingBottomRight: [348, 48],
      maxZoom: 1,
    });
  });

  it('opens on a tall screen above the sheet that covers its lower part', () => {
    const { asked, map } = aView({ left: 0, top: 0, right: 800, bottom: 250 });

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();

    expect(map.fitBounds).toHaveBeenCalledWith(everything, {
      paddingTopLeft: [24, 24],
      paddingBottomRight: [24, 374],
      maxZoom: undefined,
    });
  });

  it('shows the view again, clear of the sidebar, when the part of the map that is seen changes', () => {
    const { view, seenPart, map, fitted } = aView();
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    seenPart.set({ left: 0, top: 0, right: 500, bottom: 600 });
    settle();

    expect(fitted()).toEqual([route, route]);
    expect(map.fitBounds.mock.calls[1][1].paddingBottomRight).toEqual([348, 48]);
  });

  it('lets go of the view once the map is dragged, so a change of the seen part keeps where it is', () => {
    const { view, seenPart, fire, fitted, map } = aView();
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    fire('dragstart');
    seenPart.set({ left: 0, top: 0, right: 500, bottom: 600 });
    settle();

    expect(fitted()).toEqual([route]);
    expect(map.invalidateSize).toHaveBeenLastCalledWith();
  });

  it('lets go of the view once the map is zoomed by hand, but not when it zooms to show it', async () => {
    const { view, seenPart, fire, fitted } = aView();
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });
    fire('zoomstart');
    fire('moveend');

    seenPart.set({ left: 0, top: 0, right: 500, bottom: 600 });
    settle();
    await nextFrame();
    await nextFrame();
    fire('moveend');
    const shown = fitted();
    fire('zoomstart');
    seenPart.set(wholeScreen);
    settle();

    expect(shown.at(-1)).toBe(route);
    expect(fitted()).toEqual(shown);
  });

  it('lets go of the view once the highlight is let go', () => {
    const { asked, seenPart, fitted } = aView();
    asked.highlight.set(theFactory);
    settle();

    asked.highlight.set(null);
    settle();
    seenPart.set({ left: 0, top: 0, right: 500, bottom: 600 });
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('ends a fling before it shows a view, so the fling does not carry the view away', () => {
    const { view, map } = aView();

    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    expect(map._stop).toHaveBeenCalledBefore(map.fitBounds);
  });

  it('shows the view once more when Leaflet starts the zoom of an earlier fit after a later one', async () => {
    const { view, seenPart, map, fire } = aView();
    view.highlight({ bounds: route, margin: 48 });
    seenPart.set({ ...wholeScreen, bottom: 300 });
    settle();
    fire('moveend');

    fire('zoomstart');
    await nextFrame();

    expect(map.fitBounds).toHaveBeenCalledTimes(3);
    expect(map.fitBounds.mock.lastCall?.[1].paddingBottomRight).toEqual([48, 348]);

    await nextFrame();
    expect(map.fitBounds).toHaveBeenCalledTimes(3);
  });

  it('shows a view asked for while a zoom is still running once that zoom ends, as the map would drop it', () => {
    const { view, map, fire, fitted } = aView();
    map._animatingZoom = true;

    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });
    expect(fitted()).toEqual([]);
    map._animatingZoom = false;
    fire('moveend');

    expect(fitted()).toEqual([route]);
  });

  const wholeWorld: MapExtent = [
    [-500, -500],
    [500, 500],
  ];

  it('makes room for a place before it moves there', () => {
    const { asked, extent, map } = aView();

    asked.link.set(theLinkedBuilding);
    extent.set(wholeWorld);
    settle();

    expect(map.setMaxBounds).toHaveBeenLastCalledWith(L.latLngBounds(wholeWorld));
    expect(map.setMaxBounds.mock.invocationCallOrder.at(-1)).toBeLessThan(
      map.fitBounds.mock.invocationCallOrder[0],
    );
  });

  it('is held to the world again once the map has another size', () => {
    const { extent, map, fire } = aView();
    extent.set(wholeWorld);
    settle();
    map.setMaxBounds.mockClear();

    fire('resize');

    expect(map.setMaxBounds).toHaveBeenCalledExactlyOnceWith(L.latLngBounds(wholeWorld));
  });

  it('takes a zoom to stay within the world for its own, not for the player moving it', () => {
    const { view, extent, seenPart, map, fire, fitted } = aView();
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });
    fire('moveend');
    map.getZoom.mockReturnValue(-3);
    map.setZoom.mockImplementation(() => fire('zoomstart'));

    extent.set(wholeWorld);
    settle();
    seenPart.set({ left: 0, top: 0, right: 500, bottom: 600 });
    settle();

    expect(map.setZoom).toHaveBeenCalled();
    expect(fitted()).toEqual([route, route]);
  });

  it('moves the map no more once the page is left, not even for a view that waits for a zoom to end', () => {
    const { view, map, fire, fitted } = aView();
    map._animatingZoom = true;
    view.highlight({ bounds: route, margin: 48, maxZoom: 1 });

    TestBed.resetTestingModule();
    map._animatingZoom = false;
    fire('moveend');

    expect(map.remove).toHaveBeenCalledOnce();
    expect(fitted()).toEqual([]);
  });

  describe('on a map Leaflet has to pan back inside its extent', () => {
    function aRealMap() {
      const width = vi.spyOn(Element.prototype, 'clientWidth', 'get').mockReturnValue(800);
      const height = vi.spyOn(Element.prototype, 'clientHeight', 'get').mockReturnValue(600);
      onTestFinished(() => {
        width.mockRestore();
        height.mockRestore();
      });
      const { view, asked, extent } = whatIsAsked();
      const map = L.map(document.createElement('div'), {
        crs: L.CRS.Simple,
        minZoom: -4,
        maxZoom: 3,
      });
      extent.set([
        [-9000, -1000],
        [1000, 12_000],
      ]);
      asked.highlight.set(notFoundYet(theFactory));
      view.attach(map);
      asked.everything.set({ bounds: L.latLngBounds([-4500, 4000], [-2500, 6000]), margin: 24 });
      settle();
      return { map, asked };
    }

    it('does not take its own zoom for the player moving the map', () => {
      const { map, asked } = aRealMap();
      const onEverything = map.getZoom();

      asked.highlight.set(theFactory);
      settle();

      expect(onEverything).toBeLessThan(0);
      expect(map.getZoom()).toBe(1);
    });
  });
});
