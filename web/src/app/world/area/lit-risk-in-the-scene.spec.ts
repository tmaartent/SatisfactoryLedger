import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Area } from './area-model';
import { litRiskInTheScene, RiskToLight } from './lit-risk-in-the-scene';

const anArea: Area = { x0: -10000, y0: -10000, x1: 10000, y1: 10000 };

const line = (id: string, from: number, to: number): RiskToLight['lines'][number] => ({
  id,
  curve: [from, to].map((x) => ({
    location: { x, y: 0, z: 5 },
    arriveTangent: { x: to - from, y: 0, z: 0 },
    leaveTangent: { x: to - from, y: 0, z: 0 },
  })),
});

const aRisk = (more: Partial<RiskToLight>): RiskToLight => ({
  what: 'a risk',
  lines: [],
  position: null,
  ...more,
});

function lighting(first: RiskToLight | null) {
  const risk = signal(first);
  const { drawing, lit } = TestBed.runInInjectionContext(() =>
    litRiskInTheScene({ risk, area: () => anArea }),
  );
  TestBed.tick();
  const [{ group }] = drawing;
  return {
    lit,
    dispose: () => drawing.forEach((one) => one.dispose()),
    drawn: (name: string) => group.children.filter((object) => object.name === name),
    light: (next: RiskToLight | null) => {
      risk.set(next);
      TestBed.tick();
    },
  };
}

const colourOf = (object: THREE.Object3D) =>
  object instanceof THREE.Mesh && object.material instanceof THREE.MeshBasicMaterial
    ? object.material.color.getHexString()
    : null;

const aLabel = () => {
  const map = new THREE.Texture();
  return { map, label: new THREE.Sprite(new THREE.SpriteMaterial({ map })) };
};

describe('a lit risk in the scene', () => {
  it('lights its lines and a ring at its place in yellow', () => {
    const { drawn } = lighting(
      aRisk({ lines: [line('a', 0, 20), line('b', 20, 40)], position: { x: 30, y: 0, z: 5 } }),
    );

    const [lines] = drawn('picked-risk');
    const [ring] = drawn('picked-risk-place');
    expect(lines.userData['ids']).toEqual(['a', 'b']);
    expect(ring.position.x).toBeCloseTo(30);
    expect([lines, ring].map(colourOf)).toEqual(['ffeb3b', 'ffeb3b']);
  });

  it('frames all it draws, and answers the pointer over its meshes alone', () => {
    const { label } = aLabel();
    label.position.set(60, 5, 0);
    const { lit, drawn } = lighting(
      aRisk({ position: { x: 0, y: 0, z: 5 }, pieces: () => [label] }),
    );

    expect(lit()?.what).toBe('a risk');
    expect(lit()?.bounds.containsPoint(new THREE.Vector3(60, 5, 0))).toBe(true);
    expect(lit()?.pointerOver).toEqual(drawn('picked-risk-place'));
  });

  it('is nothing when the risk has no line and no place to draw', () => {
    expect(lighting(aRisk({})).lit()).toBeNull();
  });

  it('goes out when no risk is chosen, and lets go of what it drew', () => {
    const { map, label } = aLabel();
    const letGo = vi.fn();
    map.addEventListener('dispose', letGo);
    const { lit, drawn, light } = lighting(
      aRisk({ position: { x: 0, y: 0, z: 5 }, pieces: () => [label] }),
    );

    light(null);

    expect(lit()).toBeNull();
    expect(drawn('picked-risk-place')).toEqual([]);
    expect(letGo).toHaveBeenCalledOnce();
  });

  it('lets go of what it drew when the scene is left', () => {
    const { map, label } = aLabel();
    const letGo = vi.fn();
    map.addEventListener('dispose', letGo);

    lighting(aRisk({ pieces: () => [label] })).dispose();

    expect(letGo).toHaveBeenCalledOnce();
  });
});
