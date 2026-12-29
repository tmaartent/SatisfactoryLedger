import { computed } from '@angular/core';
import * as L from 'leaflet';

import { layerOnTheMap } from '../map/layer-on-the-map';
import { CanvasUnderTheBuildings, SeenOnTheMap } from './canvas-under-the-buildings';
import { Foundations } from './foundations';
import { PieceFromAbove, PlaceFromAbove, SlabFromAbove } from './slabs-from-above';

const Fill = '#dfe5ea';
const Edge = '#263238';
const Strength = 0.5;
const EdgePixels = 1;
const FoundationCentimetres = 800;
const GridAppears = { from: 6, to: 14, strength: 0.55 };

interface DrawnSlab {
  readonly foundations: Path2D;
  readonly edge: Path2D;
  readonly x0: number;
  readonly y0: number;
  readonly x1: number;
  readonly y1: number;
}

export function foundationsOnTheMap({ fromAbove }: Pick<Foundations, 'fromAbove'>): {
  attach(map: L.Map): void;
} {
  const slabs = computed(() => fromAbove().map(drawnSlab));
  const canvas = new CanvasUnderTheBuildings((context, seen) => {
    context.fillStyle = Fill;
    context.strokeStyle = Edge;
    context.lineCap = 'square';
    for (const slab of slabs()) if (isSeen(slab, seen)) drawSlab(context, slab, seen);
  }, Strength);
  return layerOnTheMap({
    add: (map) => CanvasUnderTheBuildings.createPane(map),
    draws: [
      (map) => {
        canvas.remove();
        if (slabs().length > 0) canvas.addTo(map);
      },
    ],
  });
}

function drawSlab(
  context: CanvasRenderingContext2D,
  { foundations, edge }: DrawnSlab,
  { centimetresPerPixel }: SeenOnTheMap,
): void {
  const halfOfItGoesUnderTheFill = 2;
  context.lineWidth = halfOfItGoesUnderTheFill * EdgePixels * centimetresPerPixel;
  context.stroke(edge);
  context.fill(foundations);
  const grid = gridStrength(FoundationCentimetres / centimetresPerPixel);
  if (grid === 0) return;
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

function drawnSlab({ pieces, edge }: SlabFromAbove): DrawnSlab {
  let [x0, y0, x1, y1] = [Infinity, Infinity, -Infinity, -Infinity];
  for (const { x, y } of edge.flat()) {
    x0 = Math.min(x0, x);
    y0 = Math.min(y0, y);
    x1 = Math.max(x1, x);
    y1 = Math.max(y1, y);
  }
  return {
    foundations: new Path2D(pieces.map(svgOfPiece).join('')),
    edge: new Path2D(edge.map(([from, to]) => `M${at(from)}L${at(to)}`).join('')),
    x0,
    y0,
    x1,
    y1,
  };
}

const at = ({ x, y }: PlaceFromAbove) => `${x} ${y}`;

const svgOfPiece = ({ x, y, outline }: PieceFromAbove) =>
  `M${outline.map((corner) => at({ x: x + corner.x, y: y + corner.y })).join('L')}Z`;
