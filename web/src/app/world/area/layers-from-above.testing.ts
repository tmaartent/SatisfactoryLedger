import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { stageFromAbove } from '../stage/stage-from-above.testing';
import { Cuts } from './cuts';
import { layersInTheScene, SceneLayer } from './layers-in-the-scene';

export function layersFromAbove<Card, Says>(...layers: SceneLayer<Card, Says>[]) {
  const { stage, ...pointer } = stageFromAbove();
  const framed: THREE.Box3[] = [];
  const inTheScene = TestBed.runInInjectionContext(() =>
    layersInTheScene({
      layers,
      area: {
        cuts: new Cuts(),
        framed: signal(true),
        hitBy: () => null,
        letGo: () => undefined,
        selected: () => null,
        selectedConveyor: () => null,
        names: [],
      },
      defining: () => false,
      frame: (box) => framed.push(box),
      seen: () => ({ left: 0, top: 0, right: 1000, bottom: 600 }),
      picked: () => undefined,
    }),
  );
  inTheScene.attach(stage);
  return { ...pointer, framed, card: inTheScene.card, text: inTheScene.text };
}
