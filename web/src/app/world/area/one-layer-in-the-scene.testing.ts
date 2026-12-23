import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { stageFromAbove } from '../stage/stage-from-above.testing';
import { layersInTheScene, SceneLayer } from './layers-in-the-scene';

export function oneLayerInTheScene<Card>(layer: SceneLayer<Card>) {
  const { stage, ...pointer } = stageFromAbove();
  const framed: THREE.Box3[] = [];
  const layers = TestBed.runInInjectionContext(() =>
    layersInTheScene({
      layers: [layer],
      area: { clips: [], framed: signal(true), hitBy: () => null, letGo: () => undefined },
      defining: () => false,
      frame: (box) => framed.push(box),
      seen: () => ({ left: 0, top: 0, right: 1000, bottom: 600 }),
      picked: () => undefined,
    }),
  );
  layers.attach(stage);
  return { ...pointer, framed, card: layers.card };
}
