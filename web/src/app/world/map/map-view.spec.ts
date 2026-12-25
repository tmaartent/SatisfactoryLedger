import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { ScreenBox } from '../seen-part';
import { mapView, ViewAsked, ViewableMap } from './map-view';

const everything = L.latLngBounds([0, 0], [100, 100]);
const factory = L.latLngBounds([10, 10], [20, 20]);
const building = L.latLngBounds([5, 5], [5, 5]);
const route = L.latLngBounds([50, 50], [60, 60]);
const wholeScreen: ScreenBox = { left: 0, top: 0, right: 800, bottom: 600 };

function aMap() {
  const listeners: { type: string; once: boolean; fn: () => void }[] = [];
  const map = {
    _animatingZoom: false,
    _stop: vi.fn(),
    fitBounds: vi.fn<ViewableMap['fitBounds']>(),
    invalidateSize: vi.fn(),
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

function aView(seen = wholeScreen) {
  const asked = {
    link: signal<ViewAsked | null>(null),
    highlight: signal<ViewAsked | null>(null),
    everything: signal<ViewAsked | null>(null),
  };
  const seenPart = signal(seen);
  const uncover = vi.fn();
  const view = TestBed.runInInjectionContext(() =>
    mapView({
      link: asked.link,
      highlight: asked.highlight,
      everything: asked.everything,
      seen: seenPart,
      uncover,
      size: () => ({ width: 800, height: 600 }),
    }),
  );
  const { map, fire, fitted } = aMap();
  view.attach(map);
  TestBed.tick();
  return { view, asked, seenPart, uncover, map, fire, fitted };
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
    asked.highlight.set({ bounds: factory, margin: 48, maxZoom: 1 });
    asked.link.set({ bounds: building, margin: 0, maxZoom: 1 });
    settle();

    expect(fitted()).toEqual([building]);
  });

  it('opens on the highlighted factory rather than on everything, when both are there at once', () => {
    const { asked, fitted } = aView();

    asked.everything.set({ bounds: everything, margin: 24 });
    asked.highlight.set({ bounds: factory, margin: 48, maxZoom: 1 });
    settle();

    expect(fitted()).toEqual([factory]);
  });

  it('shows the factory of the link once the factories arrive after the world', () => {
    const { asked, fitted } = aView();
    asked.everything.set({ bounds: everything, margin: 24 });
    settle();

    asked.highlight.set({ bounds: factory, margin: 48, maxZoom: 1 });
    settle();

    expect(fitted()).toEqual([everything, factory]);
  });

  it('opens on everything only once, and never after something else was shown', () => {
    const { asked, fitted } = aView();
    asked.link.set({ bounds: building, margin: 0, maxZoom: 1 });
    settle();

    asked.everything.set({ bounds: everything, margin: 24 });
    settle();
    asked.everything.set({ bounds: route, margin: 24 });
    settle();

    expect(fitted()).toEqual([building]);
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

    asked.link.set({ bounds: building, margin: 0, maxZoom: 1 });
    settle();
    expect(uncover).toHaveBeenCalledTimes(1);

    asked.highlight.set({ bounds: factory, margin: 48, maxZoom: 1 });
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
    asked.highlight.set({ bounds: factory, margin: 48, maxZoom: 1 });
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
});
