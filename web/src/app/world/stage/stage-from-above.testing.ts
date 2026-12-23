import * as THREE from 'three';

import { Press, Stage } from './stage';

const CameraHeight = 100;

export function stageFromAbove() {
  const canvas = document.createElement('canvas');
  const handlers: ((press: Press) => void)[] = [];
  const hitsBelow = (x: number, z: number, among: readonly THREE.Object3D[]) =>
    new THREE.Raycaster(
      new THREE.Vector3(x, CameraHeight, z),
      new THREE.Vector3(0, -1, 0),
    ).intersectObjects([...among], false);
  const stage: Pick<Stage, 'scene' | 'canvas' | 'onPress' | 'hitsAt'> = {
    scene: new THREE.Scene(),
    canvas,
    onPress: (handler) => handlers.push(handler),
    hitsAt: (event, among) => hitsBelow(event.clientX, event.clientY, among),
  };
  const send = (type: string, x: number, z: number, pointerType: string) =>
    canvas.dispatchEvent(
      Object.assign(new MouseEvent(type, { clientX: x, clientY: z }), { pointerType }),
    );
  return {
    stage,
    scene: stage.scene,
    press: (x: number, z = 0, pointerType = 'mouse') => {
      send('pointerdown', x, z, pointerType);
      for (const handler of handlers)
        handler({ x, y: z, pointerType, hits: (among) => hitsBelow(x, z, among) });
    },
    hover: (x: number, z = 0) => send('pointermove', x, z, 'mouse'),
    pressDown: () => send('pointerdown', 0, 0, 'mouse'),
    leave: (pointerType = 'mouse') => send('pointerleave', 0, 0, pointerType),
    turnWheel: () => canvas.dispatchEvent(new WheelEvent('wheel')),
  };
}
