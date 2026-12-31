import { DestroyRef, inject, untracked } from '@angular/core';
import * as L from 'leaflet';

import { layerOnTheMap } from '../map/layer-on-the-map';
import { everythingFromAbove, ShownFromAbove } from '../shown/what-is-shown';
import { CanvasUnderTheBuildings, Paint, SeenOnTheMap } from './canvas-under-the-buildings';
import { Foundations } from './foundations';
import { Outline, SlabFromAbove } from './slabs-from-above';

const Fill = '#dfe5ea';
const Edge = '#263238';
const Strength = 0.5;
const EdgePixels = 1;
const OfTheHighlighted = { strength: 0.8, edgePixels: 3 };
const FoundationCentimetres = 800;
const MillisecondsPerFrame = 8;
const GridAppears = { from: 6, to: 14, strength: 0.55 };

export interface OwnSlabs {
  readonly slabs: ReadonlySet<number>;
  readonly colour: string;
}

interface EdgeStyle {
  readonly colour: string;
  readonly pixels: number;
}

interface DrawnSlab {
  readonly slab: number | null;
  readonly top: number;
  readonly foundations: Path2D;
  readonly edge: Path2D;
  readonly x0: number;
  readonly y0: number;
  readonly x1: number;
  readonly y1: number;
}

export function foundationsOnTheMap(
  { fromAbove }: Pick<Foundations, 'fromAbove'>,
  highlighted: () => OwnSlabs | null,
  whatIsShown: () => ShownFromAbove,
  layerIsShown: () => boolean,
): {
  attach(map: L.Map): void;
} {
  const drawn: DrawnSlab[] = [];
  let own: OwnSlabs | null = null;
  let shown = everythingFromAbove;
  const isOwn = ({ slab }: DrawnSlab) => slab !== null && !!own?.slabs.has(slab);
  const paintOthers = (slabs: readonly DrawnSlab[]) =>
    painting(
      slabs.filter((slab) => !isOwn(slab)),
      { colour: Edge, pixels: EdgePixels },
    );
  const paintOwn = (slabs: readonly DrawnSlab[]) =>
    painting(
      slabs.filter((slab) => isOwn(slab) && shown.slab(slab)),
      {
        colour: own?.colour ?? Edge,
        pixels: OfTheHighlighted.edgePixels,
      },
    );
  const others = new CanvasUnderTheBuildings(
    (context, seen) => paintOthers(drawn)(context, seen),
    Strength,
  );
  const ownOnTop = new CanvasUnderTheBuildings(
    (context, seen) => paintOwn(drawn)(context, seen),
    OfTheHighlighted.strength,
  );
  let nextFrame = 0;
  const goOnWith = (slabs: readonly SlabFromAbove[]) => {
    const until = performance.now() + MillisecondsPerFrame;
    do {
      const slab = drawnSlab(slabs[drawn.length]);
      drawn.push(slab);
      others.paintOnTop(paintOthers([slab]));
      ownOnTop.paintOnTop(paintOwn([slab]));
    } while (drawn.length < slabs.length && performance.now() < until);
    if (drawn.length < slabs.length) nextFrame = requestAnimationFrame(() => goOnWith(slabs));
  };
  const startOver = () => {
    cancelAnimationFrame(nextFrame);
    drawn.length = 0;
    others.remove();
    ownOnTop.remove();
  };
  inject(DestroyRef).onDestroy(startOver);
  return layerOnTheMap({
    add: (map) => CanvasUnderTheBuildings.createPane(map),
    draws: [
      (map) => CanvasUnderTheBuildings.showPane(map, layerIsShown()),
      (map) => {
        const slabs = fromAbove();
        startOver();
        if (slabs.length === 0) return;
        own = untracked(highlighted);
        others.addTo(map);
        if (own) ownOnTop.addTo(map);
        goOnWith(slabs);
      },
      (map) => {
        const [next, shownNow] = [highlighted(), whatIsShown()];
        const isTheSameFactory = next === own;
        if (isTheSameFactory && shownNow === shown) return;
        own = next;
        shown = shownNow;
        if (drawn.length === 0) return;
        if (isTheSameFactory) {
          ownOnTop.redraw();
          return;
        }
        others.redraw();
        ownOnTop.remove();
        if (own) ownOnTop.addTo(map);
      },
    ],
  });
}

const painting =
  (slabs: readonly DrawnSlab[], edge: EdgeStyle): Paint =>
  (context, seen) => {
    context.fillStyle = Fill;
    context.lineCap = 'square';
    for (const slab of slabs) if (isSeen(slab, seen)) drawSlab(context, slab, edge, seen);
  };

function drawSlab(
  context: CanvasRenderingContext2D,
  { foundations, edge }: DrawnSlab,
  { colour, pixels }: EdgeStyle,
  { centimetresPerPixel }: SeenOnTheMap,
): void {
  const halfOfItGoesUnderTheFill = 2;
  context.strokeStyle = colour;
  context.lineWidth = halfOfItGoesUnderTheFill * pixels * centimetresPerPixel;
  context.stroke(edge);
  context.fill(foundations);
  const grid = gridStrength(FoundationCentimetres / centimetresPerPixel);
  if (grid === 0) return;
  context.strokeStyle = Edge;
  context.globalAlpha = grid;
  context.lineWidth = centimetresPerPixel;
  context.stroke(foundations);
  context.globalAlpha = 1;
}

function gridStrength(pixelsPerFoundation: number): number {
  const { from, to, strength } = GridAppears;
  return strength * Math.min(1, Math.max(0, (pixelsPerFoundation - from) / (to - from)));
}

const isSeen = (slab: DrawnSlab, seen: SeenOnTheMap) =>
  slab.x1 >= seen.x0 && slab.x0 <= seen.x1 && slab.y1 >= seen.y0 && slab.y0 <= seen.y1;

function drawnSlab(slab: SlabFromAbove): DrawnSlab {
  const edge = slab.edge();
  let [x0, y0, x1, y1] = [Infinity, Infinity, -Infinity, -Infinity];
  for (const { x, y } of edge.flat()) {
    x0 = Math.min(x0, x);
    y0 = Math.min(y0, y);
    x1 = Math.max(x1, x);
    y1 = Math.max(y1, y);
  }
  return {
    slab: slab.slab,
    top: slab.top,
    foundations: new Path2D(slab.outlines().map(svgOf).join('')),
    edge: new Path2D(edge.map(([from, to]) => `M${at(from)}L${at(to)}`).join('')),
    x0,
    y0,
    x1,
    y1,
  };
}

const at = ({ x, y }: Outline[number]) => `${x} ${y}`;

const svgOf = (outline: Outline) => `M${outline.map(at).join('L')}Z`;
