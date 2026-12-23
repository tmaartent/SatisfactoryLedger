import { computed, effect, linkedSignal, Signal, untracked } from '@angular/core';
import * as THREE from 'three';

import { TooltipText } from '../marks-on-the-map';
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
  textAt?(hit: THREE.Intersection): TooltipText | null;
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

export interface CardAtThePointer<Details> {
  details: Details;
  left: number;
  top: number;
  width: number;
  above: boolean;
}

export interface LayersInTheScene<Card> {
  readonly card: Signal<CardAtThePointer<Card> | null>;
  readonly text: Signal<CardAtThePointer<TooltipText> | null>;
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
  lit: LitInTheScene['what'] | undefined;
  text: TooltipText | null;
  metresFromCamera: number;
}

type Pointer = ScreenPoint & Pick<Press, 'hits'>;

interface PieceUnder<Card> extends PressedPiece {
  of?: { layer: SceneLayer<Card>; text: TooltipText | null };
}

interface Pressable<Card> {
  tellsText: boolean;
  hitBy(pointer: Pick<Press, 'hits'>): PieceUnder<Card> | null;
  letGo(): void;
}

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
      return at && !defining && lit.get(at.layer) === at.lit ? at : null;
    },
  });
  const pointAt = (pointer: Pointer): boolean => {
    const at = view.defining()
      ? null
      : nearest(view.layers.flatMap((layer) => litUnder(pointer, layer) ?? []));
    pointedAt.set(at);
    return at !== null;
  };

  const pressables: Pressable<Card>[] = [
    {
      tellsText: false,
      hitBy: (pointer) => view.area.hitBy(pointer),
      letGo: () => view.area.letGo(),
    },
    ...view.layers.flatMap((layer) => {
      const { pieces } = layer;
      if (!pieces) return [];
      return {
        tellsText: pieces.textAt !== undefined,
        hitBy: (pointer: Pick<Press, 'hits'>) =>
          view.defining() ? null : pieceUnder(pointer, layer, pieces, view.area.clips),
        letGo: () => pieces.letGo(),
      };
    }),
  ];
  const nearestUnder = (pointer: Pick<Press, 'hits'>) =>
    nearest(
      pressables.flatMap((owner) => {
        const piece = owner.hitBy(pointer);
        return piece ? { owner, piece, metresFromCamera: piece.metresFromCamera } : [];
      }),
    );
  const textUnder = (pointer: Pointer): PointedAt<Card> | null => {
    if (!pressables.some((owner) => owner.tellsText && owner.hitBy(pointer)?.of?.text)) return null;
    const piece = nearestUnder(pointer)?.piece;
    if (!piece?.of?.text) return null;
    const { layer, text } = piece.of;
    const { x, y } = pointer;
    return { x, y, layer, text, lit: layer.lit()?.what, metresFromCamera: piece.metresFromCamera };
  };
  const press = (pressed: Press): void => {
    if (pressed.pointerType !== 'mouse' && pointAt(pressed)) return;
    const hit = nearestUnder(pressed);
    for (const owner of pressables) if (owner !== hit?.owner) owner.letGo();
    if (!hit) return;
    hit.piece.pick();
    view.picked();
  };

  const besideThePointer = <Details>(
    detailsOf: (at: PointedAt<Card>) => Details | null | undefined,
  ): Signal<CardAtThePointer<Details> | null> =>
    computed(() => {
      const at = pointedAt();
      const details = at && detailsOf(at);
      if (!at || !details) return null;
      return {
        details,
        top: at.y,
        width: CardWidthPixels,
        ...cardPlace(at, view.seen(), CardWidthPixels),
      };
    });

  return {
    card: besideThePointer(({ layer, text }) => (text ? null : layer.card?.())),
    text: besideThePointer(({ text }) => text),
    attach: (stage) => {
      for (const { group } of view.layers.flatMap((layer) => layer.drawing)) stage.scene.add(group);
      stage.onPress(press);
      stage.canvas.addEventListener('pointermove', (event) => {
        if (event.pointerType !== 'mouse' || event.buttons !== 0) return;
        const rect = stage.canvas.getBoundingClientRect();
        const pointer: Pointer = {
          x: event.clientX - rect.left,
          y: event.clientY - rect.top,
          hits: (among) => stage.hitsAt(event, among),
        };
        if (!pointAt(pointer)) pointedAt.set(textUnder(pointer));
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
    ? {
        layer,
        lit: lit.what,
        text: null,
        metresFromCamera: hit.distance,
        x: pointer.x,
        y: pointer.y,
      }
    : null;
}

function pieceUnder<Card>(
  pointer: Pick<Press, 'hits'>,
  layer: SceneLayer<Card>,
  pieces: LayerPieces,
  clips: readonly THREE.Plane[],
): PieceUnder<Card> | null {
  standWhereDrawn(layer);
  const hit = pointer
    .hits(pieces.pressable())
    .find((hit) => clips.every((plane) => plane.distanceToPoint(hit.point) >= 0));
  const pick = hit && pieces.pickAt(hit);
  return pick
    ? { metresFromCamera: hit.distance, pick, of: { layer, text: pieces.textAt?.(hit) ?? null } }
    : null;
}

function standWhereDrawn<Card>(layer: SceneLayer<Card>): void {
  for (const { group } of layer.drawing) group.updateMatrixWorld(true);
}

function nearest<Hit extends { metresFromCamera: number }>(hits: Hit[]): Hit | null {
  return hits.sort((a, b) => a.metresFromCamera - b.metresFromCamera).at(0) ?? null;
}
