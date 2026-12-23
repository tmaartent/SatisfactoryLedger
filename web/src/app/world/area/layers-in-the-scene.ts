import { computed, effect, linkedSignal, Signal, untracked } from '@angular/core';
import * as THREE from 'three';

import { ScreenBox } from '../seen-part';
import { Press, ScreenPoint, Stage } from '../stage/stage';
import { AreaInTheScene, PressedPiece } from './area-in-the-scene';
import { cardPlace } from './selection';

export interface LayerDrawing {
  readonly group: THREE.Object3D;
  dispose(): void;
}

export interface LayerPieces {
  pressable(): readonly THREE.Object3D[];
  pickAt(hit: THREE.Intersection): (() => void) | null;
  letGo(): void;
}

export interface LitInTheScene {
  what: object | string;
  bounds: THREE.Box3;
  pointerOver: readonly THREE.Object3D[];
}

export interface SceneLayer<Card = never> {
  readonly drawing: readonly LayerDrawing[];
  readonly pieces?: LayerPieces;
  readonly lit: Signal<LitInTheScene | null>;
  readonly card?: Signal<Card | null>;
}

export interface LitCard<Card> {
  details: Card;
  left: number;
  top: number;
  width: number;
  above: boolean;
}

export interface LayersInTheScene<Card> {
  readonly card: Signal<LitCard<Card> | null>;
  attach(stage: Pick<Stage, 'scene' | 'canvas' | 'onPress' | 'hitsAt'>): void;
  dispose(): void;
}

export interface LayersView<Card> {
  layers: readonly SceneLayer<Card>[];
  area: Pick<AreaInTheScene, 'clips' | 'framed' | 'hitBy' | 'letGo'>;
  defining: () => boolean;
  frame: (box: THREE.Box3) => void;
  seen: () => ScreenBox;
  picked: () => void;
}

interface PointedAt<Card> extends ScreenPoint {
  layer: SceneLayer<Card>;
  what: LitInTheScene['what'];
  metresFromCamera: number;
}

type Pointer = ScreenPoint & Pick<Press, 'hits'>;

const CardWidthPixels = 280;

export function layersInTheScene<Card>(view: LayersView<Card>): LayersInTheScene<Card> {
  for (const layer of view.layers) frameOnce(layer, view);

  const pointedAt = linkedSignal<
    { defining: boolean; lit: Map<SceneLayer<Card>, LitInTheScene['what'] | undefined> },
    PointedAt<Card> | null
  >({
    source: () => ({
      defining: view.defining(),
      lit: new Map(view.layers.map((layer) => [layer, layer.lit()?.what])),
    }),
    computation: ({ defining, lit }, before) => {
      const at = before?.value ?? null;
      return at && !defining && lit.get(at.layer) === at.what ? at : null;
    },
  });
  const pointAt = (pointer: Pointer): boolean => {
    const at = view.defining()
      ? null
      : nearest(view.layers.flatMap((layer) => litUnder(pointer, layer) ?? []));
    pointedAt.set(at);
    return at !== null;
  };

  const pressables = [
    view.area,
    ...view.layers.flatMap((layer) => {
      const { pieces } = layer;
      if (!pieces) return [];
      return {
        hitBy: (press: Press) =>
          view.defining() ? null : pieceUnder(press, layer, pieces, view.area.clips),
        letGo: () => pieces.letGo(),
      };
    }),
  ];
  const press = (pressed: Press): void => {
    if (pressed.pointerType !== 'mouse' && pointAt(pressed)) return;
    const hit = nearest(
      pressables.flatMap((owner) => {
        const piece = owner.hitBy(pressed);
        return piece ? { owner, piece, metresFromCamera: piece.metresFromCamera } : [];
      }),
    );
    for (const owner of pressables) if (owner !== hit?.owner) owner.letGo();
    if (!hit) return;
    hit.piece.pick();
    view.picked();
  };

  return {
    card: computed(() => {
      const at = pointedAt();
      const details = at?.layer.card?.();
      if (!at || !details) return null;
      return {
        details,
        top: at.y,
        width: CardWidthPixels,
        ...cardPlace(at, view.seen(), CardWidthPixels),
      };
    }),
    attach: (stage) => {
      for (const { group } of view.layers.flatMap((layer) => layer.drawing)) stage.scene.add(group);
      stage.onPress(press);
      stage.canvas.addEventListener('pointermove', (event) => {
        if (event.pointerType !== 'mouse' || event.buttons !== 0) return;
        const rect = stage.canvas.getBoundingClientRect();
        pointAt({
          x: event.clientX - rect.left,
          y: event.clientY - rect.top,
          hits: (among) => stage.hitsAt(event, among),
        });
      });
      const close = () => pointedAt.set(null);
      stage.canvas.addEventListener('pointerleave', (event) => {
        if (event.pointerType === 'mouse') close();
      });
      stage.canvas.addEventListener('pointerdown', close);
      stage.canvas.addEventListener('wheel', close, { passive: true });
    },
    dispose: () => {
      for (const drawing of view.layers.flatMap((layer) => layer.drawing)) drawing.dispose();
    },
  };
}

function frameOnce<Card>(
  layer: SceneLayer<Card>,
  { area, frame }: Pick<LayersView<Card>, 'area' | 'frame'>,
): void {
  let framed: LitInTheScene['what'] | null = null;
  effect(() => {
    const lit = layer.lit();
    if (!area.framed()) return;
    if (lit && lit.what !== framed) untracked(() => frame(lit.bounds));
    framed = lit?.what ?? null;
  });
}

function litUnder<Card>(pointer: Pointer, layer: SceneLayer<Card>): PointedAt<Card> | null {
  const lit = layer.lit();
  if (!lit || !layer.card?.()) return null;
  standWhereDrawn(layer);
  const hit = pointer.hits(lit.pointerOver).at(0);
  return hit
    ? { layer, what: lit.what, metresFromCamera: hit.distance, x: pointer.x, y: pointer.y }
    : null;
}

function pieceUnder<Card>(
  press: Press,
  layer: SceneLayer<Card>,
  pieces: LayerPieces,
  clips: readonly THREE.Plane[],
): PressedPiece | null {
  standWhereDrawn(layer);
  const hit = press
    .hits(pieces.pressable())
    .find((hit) => clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
  const pick = hit && pieces.pickAt(hit);
  return pick ? { metresFromCamera: hit.distance, pick } : null;
}

function standWhereDrawn<Card>(layer: SceneLayer<Card>): void {
  for (const { group } of layer.drawing) group.updateMatrixWorld(true);
}

function nearest<Hit extends { metresFromCamera: number }>(hits: Hit[]): Hit | null {
  return hits.sort((a, b) => a.metresFromCamera - b.metresFromCamera).at(0) ?? null;
}
