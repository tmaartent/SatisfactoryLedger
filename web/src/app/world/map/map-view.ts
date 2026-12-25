import { DestroyRef, effect, inject, Signal, untracked } from '@angular/core';
import * as L from 'leaflet';

import { ScreenBox } from '../seen-part';

export interface ViewAsked {
  bounds: L.LatLngBounds;
  margin: number;
  topMargin?: number;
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
  uncover: () => void;
  size: () => { width: number; height: number };
}

export interface MapView {
  highlight(view: ViewAsked): void;
  attach(map: ViewableMap): void;
}

type Ask = 'link' | 'highlight' | 'everything';

const strongestFirst: readonly Ask[] = ['link', 'highlight', 'everything'];

export function mapView(asks: MapViewAsks): MapView {
  let map: ViewableMap | undefined;
  let remembered: ViewAsked | null = null;
  let zoomStartedHere = false;
  let fitsThisFrame = 0;
  let frame = 0;
  let shownAny = false;
  let lastAsked: Record<Ask, ViewAsked | null> = { link: null, highlight: null, everything: null };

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

  const correctTheZoomLeafletStartsLateForAnEarlierFit = () => {
    fitsThisFrame += 1;
    cancelAnimationFrame(frame);
    frame = requestAnimationFrame(() => {
      const overtaken = fitsThisFrame > 1;
      fitsThisFrame = 0;
      if (overtaken) showAgain();
    });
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
      paddingTopLeft: [view.margin + covered.left, (view.topMargin ?? view.margin) + covered.top],
      paddingBottomRight: [view.margin + covered.right, view.margin + covered.bottom],
      maxZoom: view.maxZoom,
    });
    correctTheZoomLeafletStartsLateForAnEarlierFit();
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

  const showUncovered = (view: ViewAsked) => {
    asks.uncover();
    show(view);
  };

  const showWhatWasAsked = (now: Record<Ask, ViewAsked | null>) => {
    if (!map) return;
    if (lastAsked.highlight && !now.highlight) remembered = null;
    const strongest = strongestFirst.find(
      (ask) =>
        now[ask] !== null && now[ask] !== lastAsked[ask] && (ask !== 'everything' || !shownAny),
    );
    lastAsked = now;
    const view = strongest && now[strongest];
    if (!view) return;
    shownAny = true;
    if (strongest === 'everything') show(view);
    else showUncovered(view);
  };

  inject(DestroyRef).onDestroy(() => cancelAnimationFrame(frame));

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
    highlight: showUncovered,
    attach: (attached) => {
      map = attached;
      map.on('dragstart', () => (remembered = null));
      map.on('zoomstart', () => {
        if (!zoomStartedHere && fitsThisFrame <= 1) remembered = null;
      });
      map.on('moveend', () => (zoomStartedHere = false));
      untracked(() => showWhatWasAsked(asked()));
    },
  };
}
