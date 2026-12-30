import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { CatalogFoundationShape } from '../../api/models/catalog-foundation-shape';
import { answerWith, Piece } from './foundations-answer.testing';
import { foundationsOf } from './foundations';
import { SolidSlab } from './solid-slabs';

const everywhere = { x0: -10_000, y0: -10_000, x1: 10_000, y1: 10_000 };

async function slabsOf(pieces: Piece[], area = everywhere): Promise<readonly SolidSlab[]> {
  TestBed.resetTestingModule();
  const invoke = () => Promise.resolve(answerWith(pieces));
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: { invoke } }] });
  const foundations = TestBed.runInInjectionContext(() => foundationsOf(signal({ id: 's' })));
  TestBed.tick();
  await new Promise((settled) => setTimeout(settled));
  return foundations.solidIn(area);
}

const meshSeenOnlyFromOutside = ({ triangles }: SolidSlab) =>
  new THREE.Mesh(
    new THREE.BufferGeometry().setAttribute('position', new THREE.BufferAttribute(triangles, 3)),
    new THREE.MeshBasicMaterial({ side: THREE.FrontSide }),
  );

function heightsAt(slab: SolidSlab, [x, y]: [number, number]): { top: number; bottom: number } {
  const mesh = meshSeenOnlyFromOutside(slab);
  const firstHit = (from: number, down: number) =>
    new THREE.Raycaster(
      new THREE.Vector3(x + 0.013, from, y + 0.017),
      new THREE.Vector3(0, down, 0),
    ).intersectObject(mesh)[0].point.y;
  return { top: firstHit(100, -1), bottom: firstHit(-100, 1) };
}

function cubicMetresInside({ triangles }: SolidSlab): number {
  const corner = (index: number) => new THREE.Vector3().fromArray(triangles, index);
  let volume = 0;
  for (let index = 0; index < triangles.length; index += 9)
    volume += corner(index).dot(corner(index + 3).cross(corner(index + 6))) / 6;
  return volume;
}

function squareMetresOfWalls({ triangles }: SolidSlab): number {
  const corner = (index: number) => new THREE.Vector3().fromArray(triangles, index);
  let area = 0;
  for (let index = 0; index < triangles.length; index += 9) {
    const triangle = new THREE.Triangle(corner(index), corner(index + 3), corner(index + 6));
    if (Math.abs(triangle.getNormal(new THREE.Vector3()).y) < 0.01) area += triangle.getArea();
  }
  return area;
}

const metres = (lines: Float32Array) => {
  let sum = 0;
  for (let index = 0; index < lines.length; index += 6)
    sum += new THREE.Vector3()
      .fromArray(lines, index)
      .distanceTo(new THREE.Vector3().fromArray(lines, index + 3));
  return sum;
};

const NearTheEnd = 3.9;
const [west, east] = [-NearTheEnd, NearTheEnd];
const [north, south] = [-NearTheEnd, NearTheEnd];

describe('A solid foundation of 8 by 8 by 4 m', () => {
  const quarterOfAPipe = 1 - Math.PI / 4;

  it.each<
    [CatalogFoundationShape, string, { up: [number, number][]; down: [number, number][] }, number]
  >([
    ['ramp', 'slopes down to +X', { up: [[west, 0]], down: [[east, 0]] }, 128],
    ['doubleRamp', 'is one slope down to +X', { up: [[west, 0]], down: [[east, 0]] }, 128],
    ['stairs', 'steps down to +X', { up: [[west, 0]], down: [[east, 0]] }, 136],
    [
      'upCornerRamp',
      'is high at -X, +Y only',
      {
        up: [[west, south]],
        down: [
          [east, south],
          [west, north],
          [east, north],
        ],
      },
      256 / 3,
    ],
    [
      'downCornerRamp',
      'is low at -X, -Y only',
      {
        up: [
          [east, south],
          [west, south],
          [east, north],
        ],
        down: [[west, north]],
      },
      512 / 3,
    ],
    [
      'quarterPipe',
      'is full along -Y and curves down to nothing at +Y',
      {
        up: [
          [west, north],
          [east, north],
          [0, -0.2],
        ],
        down: [
          [west, south],
          [east, south],
        ],
      },
      128 * (1 + quarterOfAPipe),
    ],
    [
      'outerCornerQuarterPipe',
      'is full around -X, -Y and curves down to nothing 8 m from it',
      {
        up: [
          [west, north],
          [-1.5, -1.5],
        ],
        down: [[1.5, 1.5]],
      },
      16 * Math.PI + 26.4,
    ],
    [
      'innerCornerQuarterPipe',
      'is full but around +X, +Y',
      {
        up: [
          [west, north],
          [east, north],
          [west, south],
        ],
        down: [[east, south]],
      },
      256 - 16 * Math.PI + 16.8,
    ],
  ])('%s %s', async (of, _, { up, down }, volume) => {
    const [slab] = await slabsOf([{ of, size: [800, 800, 400] }]);

    for (const place of up) expect(heightsAt(slab, place).top).toBeGreaterThan(1.7);
    for (const place of down) expect(heightsAt(slab, place).top).toBeLessThan(-1.7);
    expect(heightsAt(slab, up[0]).bottom).toBeCloseTo(-2);
    expect(Math.abs(cubicMetresInside(slab) / volume - 1)).toBeLessThan(0.02);
  });

  it.each<
    [CatalogFoundationShape, string, { thick: [number, number][]; thin: [number, number][] }]
  >([
    ['invertedRamp', 'is thick at +X', { thick: [[east, 0]], thin: [[west, 0]] }],
    [
      'invertedUpCornerRamp',
      'is thick at -X, -Y only',
      {
        thick: [[west, north]],
        thin: [
          [east, north],
          [west, south],
          [east, south],
        ],
      },
    ],
    [
      'invertedDownCornerRamp',
      'is thin at -X, +Y only',
      {
        thick: [
          [east, north],
          [west, north],
          [east, south],
        ],
        thin: [[west, south]],
      },
    ],
    [
      'invertedQuarterPipe',
      'hangs from the top along -Y',
      { thick: [[0, north]], thin: [[0, south]] },
    ],
    [
      'invertedOuterCornerQuarterPipe',
      'hangs from the top around -X, -Y',
      { thick: [[west, north]], thin: [[1.5, 1.5]] },
    ],
    [
      'invertedInnerCornerQuarterPipe',
      'hangs from the top but around +X, +Y',
      {
        thick: [
          [west, north],
          [east, north],
          [west, south],
        ],
        thin: [[east, south]],
      },
    ],
  ])('%s is flat on top and %s', async (of, _, { thick, thin }) => {
    const [slab] = await slabsOf([{ of, size: [800, 800, 400] }]);

    for (const place of [...thick, ...thin]) expect(heightsAt(slab, place).top).toBeCloseTo(2);
    for (const place of thick) expect(heightsAt(slab, place).bottom).toBeLessThan(-1.7);
    for (const place of thin) expect(heightsAt(slab, place).bottom).toBeGreaterThan(1.7);
  });

  it('stands turned and tilted, solid from every side', async () => {
    const [tilted] = await slabsOf([{ size: [800, 800, 400], turned: 'tiltedDownTowardsX' }]);
    expect(heightsAt(tilted, [-2, 0]).top - heightsAt(tilted, [2, 0]).top).toBeCloseTo(
      4 * Math.tan(Math.PI / 6),
    );
    expect(cubicMetresInside(tilted)).toBeCloseTo(256, 2);

    const [quarter] = await slabsOf([{ of: 'ramp', size: [800, 800, 400], turned: 'quarter' }]);
    expect(heightsAt(quarter, [0, north]).top).toBeGreaterThan(1.7);
    expect(heightsAt(quarter, [0, south]).top).toBeLessThan(-1.7);

    const [over] = await slabsOf([{ of: 'ramp', size: [800, 800, 400], turned: 'upsideDown' }]);
    expect(heightsAt(over, [west, 0]).bottom).toBeLessThan(-1.7);
    expect(heightsAt(over, [east, 0]).bottom).toBeGreaterThan(1.7);
  });
});

describe('A solid slab', () => {
  const four = [
    { at: [200, 200, 0], turned: 'none' },
    { at: [-200, 200, 0], turned: 'quarter' },
    { at: [-200, -200, 0], turned: 'half' },
    { at: [200, -200, 0], turned: 'threeQuarters' },
  ] satisfies Piece[];

  it('of four outer corner extensions is a round pillar, and quarter pipes run into it', async () => {
    const extension = { of: 'outerCornerExtension' } as const;
    const pipe = { of: 'outerCornerQuarterPipe' } as const;
    const pillar = four.map((piece): Piece => ({ ...piece, ...extension, size: [400, 400, 400] }));
    const around = four.map(({ at: [x, y, z], turned }): Piece => ({
      ...pipe,
      size: [800, 800, 400],
      turned,
      at: [2 * x, 2 * y, z + 400],
    }));

    const [one] = await slabsOf(pillar);
    for (let index = 0; index < one.edge.length; index += 3)
      expect(Math.hypot(one.edge[index], one.edge[index + 2])).toBeCloseTo(4, 1);

    const [both] = await slabsOf([...pillar, ...around]);
    for (const angle of [0.1, 0.9, 1.8, 2.7, 3.6, 4.5, 5.4])
      expect(heightsAt(both, [3.8 * Math.cos(angle), 3.8 * Math.sin(angle)]).top).toBeCloseTo(6);
  });

  it('has no faces and only the grid where two foundations meet, and the edge around them', async () => {
    const [slab] = await slabsOf([{ at: [0, 0, 0] }, { at: [800, 0, 0] }]);
    const topsBottomsAndSixSides = 2 * 2 * 2 + 6 * 2;

    expect(slab.triangles.length / 9).toBe(topsBottomsAndSixSides);
    expect(cubicMetresInside(slab)).toBeCloseTo(128);
    expect(metres(slab.edge)).toBeCloseTo(2 * 48);
    expect(metres(slab.grid)).toBeCloseTo(2 * 8);
  });

  it('runs on where two half foundations meet a whole one', async () => {
    const [slab] = await slabsOf([
      { at: [0, 0, 0] },
      { at: [600, -200, 0], size: [400, 400, 100] },
      { at: [600, 200, 0], size: [400, 400, 100] },
    ]);

    expect(metres(slab.edge)).toBeCloseTo(2 * 40);
    expect(metres(slab.grid)).toBeCloseTo(2 * (8 + 4));
    expect(squareMetresOfWalls(slab)).toBeCloseTo(40);
  });

  it.each([
    [100, 50, 7],
    [200, 52, 6],
    [400, 56, 4],
    [750, 63, 0.5],
  ])(
    'has the grid and no walls where two foundations %i cm out of line meet, and the edge around them',
    async (shift, around, between) => {
      const [slab] = await slabsOf([{ at: [0, 0, 0] }, { at: [800, shift, 0] }]);

      expect(metres(slab.edge)).toBeCloseTo(2 * around);
      expect(metres(slab.grid)).toBeCloseTo(2 * between);
      expect(squareMetresOfWalls(slab)).toBeCloseTo(around);
    },
  );

  it('keeps the walls where a thin foundation meets a thick one, with the grid on top', async () => {
    const [slab] = await slabsOf([
      { at: [0, 0, 0], size: [800, 800, 400] },
      { at: [800, 200, 150], size: [800, 800, 100] },
    ]);

    expect(metres(slab.grid)).toBeCloseTo(6);
    expect(metres(slab.edge)).toBeCloseTo(52 + 2 * 32);
    expect(squareMetresOfWalls(slab)).toBeCloseTo(4 * 32 + 32);
  });

  it('looks like one foundation where two are at the same place', async () => {
    const [alone] = await slabsOf([{ at: [0, 0, 0] }, { at: [0, 0, 0] }]);
    expect(metres(alone.edge)).toBeCloseTo(2 * 32);
    expect(metres(alone.grid)).toBe(0);
    expect(squareMetresOfWalls(alone)).toBeCloseTo(32);

    const [beside] = await slabsOf([
      { at: [0, 0, 0] },
      { at: [0, 0, 0], turned: 'upsideDown' },
      { at: [800, 0, 0] },
    ]);
    expect(metres(beside.edge)).toBeCloseTo(2 * 48);
    expect(metres(beside.grid)).toBeCloseTo(2 * 8);
    expect(squareMetresOfWalls(beside)).toBeCloseTo(48);
  });

  it('has only the grid between a foundation and one upside down', async () => {
    const [slab] = await slabsOf([{ at: [0, 0, 0] }, { at: [800, 200, 0], turned: 'upsideDown' }]);

    expect(metres(slab.edge)).toBeCloseTo(2 * 52);
    expect(metres(slab.grid)).toBeCloseTo(2 * 6);
    expect(squareMetresOfWalls(slab)).toBeCloseTo(52);
  });

  it('has only the grid where a flight of ramps goes on and where it meets the slab', async () => {
    const [slab] = await slabsOf([
      { at: [0, 0, 0] },
      { of: 'ramp', at: [-800, 0, 100] },
      { of: 'ramp', at: [-1600, 0, 200] },
    ]);

    expect(metres(slab.grid)).toBeCloseTo(2 * 8);
  });

  it('is apart from the slab beside it, and holds only the foundations in the area', async () => {
    const pieces: Piece[] = [
      { at: [0, 0, 0], slab: 0 },
      { at: [800, 0, 0], slab: 1 },
      { at: [1600, 0, 0], slab: 1 },
    ];
    expect((await slabsOf(pieces)).map(cubicMetresInside)).toEqual([
      expect.closeTo(64),
      expect.closeTo(128),
    ]);

    const inPart = await slabsOf(pieces, { x0: -100, y0: -100, x1: 900, y1: 100 });
    expect(inPart.map(cubicMetresInside)).toEqual([expect.closeTo(64), expect.closeTo(64)]);
    expect(heightsAt(inPart[0], [-4, 0]).top).toBeCloseTo(0.5);
  });
});
