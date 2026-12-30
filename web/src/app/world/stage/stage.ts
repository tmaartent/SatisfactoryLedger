import * as THREE from 'three';
import { OrbitControls } from 'three/addons/controls/OrbitControls.js';

import { ScreenBox } from '../seen-part';
import { FlowArrow, flowArrow } from './flow-arrow';
import { sceneBackground } from './scene-background';

export interface StageOptions {
  far: number;
  canvasFirst?: boolean;
  clipping?: boolean;
}

export type StageRenderer = Pick<
  THREE.WebGLRenderer,
  'domElement' | 'localClippingEnabled' | 'setPixelRatio' | 'setSize' | 'render' | 'dispose'
> & { setAnimationLoop(loop: (() => void) | null): void };

export interface ScreenPoint {
  x: number;
  y: number;
}

export const PressReach = 4;

const TouchesThePage = ['pointermove', 'pointerdown', 'pointerup', 'wheel', 'keydown'];
const EveryFrameAfterATouchMilliseconds = 500;
const BetweenFramesUntouchedMilliseconds = 100;

export interface Press extends ScreenPoint {
  pointerType: string;
  hits(among: readonly THREE.Object3D[]): THREE.Intersection[];
}

export function disposeGeometry(object: THREE.Object3D): void {
  if ('geometry' in object && object.geometry instanceof THREE.BufferGeometry)
    object.geometry.dispose();
}

export function emptyGroup(group: THREE.Group, shared?: THREE.BufferGeometry): void {
  group.traverse((object) => {
    if (!shared || !(object instanceof THREE.Mesh) || object.geometry !== shared)
      disposeGeometry(object);
  });
  group.clear();
}

function webGl(): StageRenderer {
  return new THREE.WebGLRenderer({ antialias: true });
}

export class Stage {
  readonly scene = new THREE.Scene();
  readonly canvas: HTMLCanvasElement;
  private readonly element: HTMLElement;
  private readonly renderer: StageRenderer;
  private readonly camera: THREE.PerspectiveCamera;
  private readonly controls: OrbitControls;
  private readonly resizing: ResizeObserver;
  private readonly ray = new THREE.Raycaster();
  private readonly arrows = Object.assign(new THREE.Group(), { name: 'arrows' });
  private seenMiddleShift = { x: 0, y: 0 };
  private everyFrameUntil = 0;
  private drawnAt = -Infinity;

  constructor(
    element: HTMLElement,
    options: StageOptions,
    makeRenderer: () => StageRenderer = webGl,
  ) {
    this.element = element;
    this.renderer = makeRenderer();
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
    this.renderer.localClippingEnabled = options.clipping ?? false;
    this.canvas = this.renderer.domElement;
    Object.assign(this.canvas.style, { display: 'block', width: '100%', height: '100%' });
    if (options.canvasFirst) element.prepend(this.canvas);
    else element.append(this.canvas);

    this.camera = new THREE.PerspectiveCamera(45, 1, 0.5, options.far);
    this.controls = new OrbitControls(this.camera, this.canvas);
    this.controls.screenSpacePanning = true;
    this.scene.background = new THREE.Color(
      sceneBackground(getComputedStyle(element).backgroundColor),
    );
    this.scene.add(this.arrows);

    const resize = () => {
      const { clientWidth: width, clientHeight: height } = element;
      this.renderer.setSize(width, height, false);
      this.camera.aspect = width / height;
      this.lookAtTheSeenMiddle();
      this.drawEveryFrame();
    };
    this.resizing = new ResizeObserver(resize);
    this.resizing.observe(element);
    resize();

    for (const touch of TouchesThePage)
      window.addEventListener(touch, this.drawEveryFrame, { capture: true, passive: true });
    this.renderer.setAnimationLoop(() => {
      const now = performance.now();
      const moved = this.controls.update();
      const waits =
        now >= this.everyFrameUntil && now - this.drawnAt < BetweenFramesUntouchedMilliseconds;
      if (!moved && waits) return;
      this.drawnAt = now;
      this.renderer.render(this.scene, this.camera);
    });
  }

  private readonly drawEveryFrame = () => {
    this.everyFrameUntil = performance.now() + EveryFrameAfterATouchMilliseconds;
  };

  get orbiting(): boolean {
    return this.controls.enabled;
  }
  set orbiting(on: boolean) {
    this.controls.enabled = on;
  }

  onPress(handler: (press: Press) => void): void {
    let down: { x: number; y: number } | null = null;
    this.canvas.addEventListener('pointerdown', (event) => {
      down = { x: event.clientX, y: event.clientY };
    });
    this.canvas.addEventListener('pointerup', (event) => {
      const moved = down ? Math.hypot(event.clientX - down.x, event.clientY - down.y) : Infinity;
      down = null;
      if (moved > PressReach) return;
      const rect = this.canvas.getBoundingClientRect();
      handler({
        pointerType: event.pointerType,
        x: event.clientX - rect.left,
        y: event.clientY - rect.top,
        hits: (among) => this.hitsAt(event, among),
      });
    });
  }

  hitsAt(event: PointerEvent, among: readonly THREE.Object3D[]): THREE.Intersection[] {
    const rect = this.canvas.getBoundingClientRect();
    this.camera.updateMatrixWorld();
    this.ray.setFromCamera(
      new THREE.Vector2(
        ((event.clientX - rect.left) / rect.width) * 2 - 1,
        -((event.clientY - rect.top) / rect.height) * 2 + 1,
      ),
      this.camera,
    );
    return this.ray.intersectObjects([...among], false);
  }

  frame(
    box: THREE.Box3,
    from: THREE.Vector3,
    distance: (size: THREE.Vector3, aspect: number) => number,
    seen: ScreenBox = this.whole(),
  ): void {
    const into = this.seenOrWhole(seen);
    this.lookInto(into);
    const intoHeight = into.bottom - into.top;
    const middle = box.getCenter(new THREE.Vector3());
    const size = box.getSize(new THREE.Vector3());
    const back =
      distance(size, (into.right - into.left) / intoHeight) *
      (this.element.clientHeight / intoHeight);
    this.camera.position.copy(middle).add(from.clone().normalize().multiplyScalar(back));
    this.controls.target.copy(middle);
    this.controls.update();
  }

  lookInto(seen: ScreenBox): void {
    const { clientWidth: width, clientHeight: height } = this.element;
    const into = this.seenOrWhole(seen);
    this.seenMiddleShift = {
      x: width / 2 - (into.left + into.right) / 2,
      y: height / 2 - (into.top + into.bottom) / 2,
    };
    this.lookAtTheSeenMiddle();
  }

  private seenOrWhole(seen: ScreenBox): ScreenBox {
    return seen.right > seen.left && seen.bottom > seen.top ? seen : this.whole();
  }

  private whole(): ScreenBox {
    const { clientWidth: width, clientHeight: height } = this.element;
    return { left: 0, top: 0, right: width, bottom: height };
  }

  private lookAtTheSeenMiddle(): void {
    const { clientWidth: width, clientHeight: height } = this.element;
    const { x, y } = this.seenMiddleShift;
    if (x === 0 && y === 0) this.camera.clearViewOffset();
    else this.camera.setViewOffset(width, height, x, y, width, height);
    this.camera.updateProjectionMatrix();
  }

  onScreen(point: THREE.Vector3): ScreenPoint | null {
    this.camera.updateMatrixWorld();
    const projected = point.clone().project(this.camera);
    if (projected.z > 1) return null;
    const { clientWidth: width, clientHeight: height } = this.element;
    return { x: ((projected.x + 1) / 2) * width, y: ((1 - projected.y) / 2) * height };
  }

  showArrows(arrows: readonly FlowArrow[]): void {
    this.arrows.clear();
    for (const arrow of arrows) this.arrows.add(flowArrow(arrow.at, arrow.along, arrow.way));
  }

  dispose(): void {
    this.renderer.setAnimationLoop(null);
    for (const touch of TouchesThePage)
      window.removeEventListener(touch, this.drawEveryFrame, { capture: true });
    this.resizing.disconnect();
    this.arrows.clear();
    this.controls.dispose();
    this.renderer.dispose();
  }
}
