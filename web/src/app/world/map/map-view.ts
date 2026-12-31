import { DestroyRef, effect, inject, Signal, untracked } from '@angular/core';
import * as L from 'leaflet';

import { ScreenBox } from '../seen-part';
import { HoldableLeafletMap, holdToExtent, MapExtent } from './hold-to-extent';
import {
  RemovableLeafletMap,
  removeMapWorkingAroundLeafletAnimations,
} from './leaflet-animations-workaround';

export interface ViewAsked {
  bounds: L.LatLngBounds;
  margin: number;
  topMargin?: number;
  maxZoom?: number;
  keepsACloserZoom?: true;
}

export interface ViewRequest {
  what: string | object;
  view: ViewAsked | null;
}

export interface ViewableMap extends HoldableLeafletMap, RemovableLeafletMap {
  _stop(): unknown;
  setView(centre: [number, number], zoom: number): unknown;
  fitBounds(bounds: L.LatLngBounds, options: L.FitBoundsOptions): unknown;
  invalidateSize(options?: { pan: boolean }): unknown;
  on(type: string, fn: () => void): unknown;
  once(type: string, fn: () => void): unknown;
}

export interface MapViewAsks {
  link: () => ViewRequest | null;
  highlight: () => ViewRequest | null;
  everything: () => ViewAsked | null;
  extent: () => MapExtent | null;
  leastZoomWithoutExtent: number;
  seen: Signal<ScreenBox>;
  uncover: () => void;
  size: () => { width: number; height: number };
}

export interface MapView {
  highlight(view: ViewAsked): void;
  attach(map: ViewableMap): void;
}

type Ask = 'link' | 'highlight' | 'everything';

type Asked = Record<Ask, ViewRequest | null>;

interface RequestState {
  what: string | object | null;
  turn: number;
  over: boolean;
}

const ZoomBeforeAnythingIsAskedFor = -3;

const strongestFirst: readonly Ask[] = ['link', 'highlight', 'everything'];

export function mapView(asks: MapViewAsks): MapView {
  let map: ViewableMap | undefined;
  let remembered: ViewAsked | null = null;
  let holding = false;
  let fitsThisFrame = 0;
  let frame = 0;
  let turn = 0;
  const requests: Record<Ask, RequestState> = {
    link: { what: null, turn, over: true },
    highlight: { what: null, turn, over: true },
    everything: { what: null, turn, over: true },
  };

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

  const zoomsByItself = () => holding || fitsThisFrame > 0;

  const correctTheZoomLeafletStartsLateForAnEarlierFit = () => {
    cancelAnimationFrame(frame);
    frame = requestAnimationFrame(() => {
      const overtaken = fitsThisFrame > 1;
      fitsThisFrame = 0;
      if (overtaken) showAgain();
    });
  };

  const holdToTheExtent = () => {
    if (!map) return;
    holding = true;
    holdToExtent(map, untracked(asks.extent), asks.leastZoomWithoutExtent);
    holding = false;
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
    fitsThisFrame += 1;
    const { maxZoom, keepsACloserZoom } = view;
    shown.fitBounds(view.bounds, {
      paddingTopLeft: [view.margin + covered.left, (view.topMargin ?? view.margin) + covered.top],
      paddingBottomRight: [view.margin + covered.right, view.margin + covered.bottom],
      maxZoom:
        keepsACloserZoom && maxZoom !== undefined ? Math.max(maxZoom, shown.getZoom()) : maxZoom,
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

  const newestThenStrongest = () =>
    [...strongestFirst].sort((one, other) => requests[other].turn - requests[one].turn);

  const letGoOf = (given: readonly Ask[]) => {
    for (const ask of given) requests[ask].over = true;
  };

  const leaveItToThePlayer = () => {
    remembered = null;
    letGoOf(strongestFirst);
  };

  const takeIn = (now: Asked) => {
    turn += 1;
    for (const ask of strongestFirst) {
      const what = now[ask]?.what ?? null;
      if (what !== requests[ask].what) requests[ask] = { what, turn, over: false };
    }
  };

  const showWhatWasAsked = (now: Asked) => {
    if (!map) return;
    if (requests.highlight.what && !now.highlight) remembered = null;
    takeIn(now);
    const inOrder = newestThenStrongest();
    const next = inOrder.find((ask) => now[ask]?.view && !requests[ask].over);
    const view = next && now[next]?.view;
    if (!view) return;
    letGoOf(inOrder.slice(inOrder.indexOf(next)));
    if (next === 'everything') show(view);
    else showUncovered(view);
  };

  inject(DestroyRef).onDestroy(() => {
    cancelAnimationFrame(frame);
    const left = map;
    map = undefined;
    if (left) removeMapWorkingAroundLeafletAnimations(left);
  });

  const asked = (): Asked => ({
    link: asks.link(),
    highlight: asks.highlight(),
    everything: { what: 'everything', view: asks.everything() },
  });
  effect(() => {
    asks.extent();
    untracked(holdToTheExtent);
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
    highlight: (view) => {
      letGoOf(strongestFirst);
      showUncovered(view);
    },
    attach: (attached) => {
      map = attached;
      map.setView([0, 0], ZoomBeforeAnythingIsAskedFor);
      map.on('dragstart', leaveItToThePlayer);
      map.on('zoomstart', () => {
        if (!zoomsByItself()) leaveItToThePlayer();
      });
      map.on('resize', holdToTheExtent);
      holdToTheExtent();
      untracked(() => showWhatWasAsked(asked()));
    },
  };
}
