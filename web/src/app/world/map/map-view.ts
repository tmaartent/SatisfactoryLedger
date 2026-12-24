import { effect, Signal, untracked } from '@angular/core';
import * as L from 'leaflet';

import { ScreenBox } from '../seen-part';

export interface ViewAsked {
  bounds: L.LatLngBounds;
  margin: number;
  maxZoom?: number;
}

export interface ViewableMap {
  _animatingZoom: boolean;
  _stop(): unknown;
  fitBounds(bounds: L.LatLngBounds, options: L.FitBoundsOptions): unknown;
  invalidateSize(options?: { pan: boolean }): unknown;
  on(type: string, fn: () => void): unknown;
  once(type: string, fn: () => void): unknown;
}

export interface MapViewAsks {
  link: () => ViewAsked | null;
  highlight: () => ViewAsked | null;
  everything: () => ViewAsked | null;
  seen: Signal<ScreenBox>;
  size: () => { width: number; height: number };
}

export interface MapView {
  highlight(bounds: L.LatLngBounds, margin: number, maxZoom?: number): void;
  attach(map: ViewableMap): void;
}

type Why = 'link' | 'highlight' | 'everything';

const strongestFirst: readonly Why[] = ['link', 'highlight', 'everything'];

export function mapView(asks: MapViewAsks): MapView {
  let map: ViewableMap | undefined;
  let remembered: ViewAsked | null = null;
  let zoomStartedHere = false;
  let shownAny = false;
  let before: Record<Why, ViewAsked | null> = { link: null, highlight: null, everything: null };

  const coveredSides = () => {
    const seen = untracked(asks.seen);
    const { width, height } = asks.size();
    if (seen.right <= seen.left || seen.bottom <= seen.top)
      return { top: 0, right: 0, bottom: 0, left: 0 };
    return {
      top: seen.top,
      right: width - seen.right,
      bottom: height - seen.bottom,
      left: seen.left,
    };
  };

  const show = (view: ViewAsked) => {
    if (!map) return;
    const shown = map;
    const covered = coveredSides();
    remembered = view;
    shown._stop();
    if (shown._animatingZoom) {
      shown.once('moveend', showAgain);
      return;
    }
    zoomStartedHere = true;
    shown.fitBounds(view.bounds, {
      paddingTopLeft: [view.margin + covered.left, view.margin + covered.top],
      paddingBottomRight: [view.margin + covered.right, view.margin + covered.bottom],
      maxZoom: view.maxZoom,
    });
  };

  function showAgain(): void {
    if (!map) return;
    if (!remembered) {
      map.invalidateSize();
      return;
    }
    map.invalidateSize({ pan: false });
    show(remembered);
  }

  const showWhatWasAsked = (now: Record<Why, ViewAsked | null>) => {
    if (!map) return;
    if (before.highlight && !now.highlight) remembered = null;
    const why = strongestFirst.find(
      (reason) =>
        now[reason] !== null &&
        now[reason] !== before[reason] &&
        (reason !== 'everything' || !shownAny),
    );
    before = now;
    const view = why && now[why];
    if (!view) return;
    shownAny = true;
    show(view);
  };

  const asked = () => ({
    link: asks.link(),
    highlight: asks.highlight(),
    everything: asks.everything(),
  });
  effect(() => {
    const now = asked();
    untracked(() => showWhatWasAsked(now));
  });
  effect(() => {
    asks.seen();
    untracked(showAgain);
  });

  return {
    highlight: (bounds, margin, maxZoom) => show({ bounds, margin, maxZoom }),
    attach: (attached) => {
      map = attached;
      map.on('dragstart', () => (remembered = null));
      map.on('zoomstart', () => {
        if (!zoomStartedHere) remembered = null;
      });
      map.on('moveend', () => (zoomStartedHere = false));
      untracked(() => showWhatWasAsked(asked()));
    },
  };
}
