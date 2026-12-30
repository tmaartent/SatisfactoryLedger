import { HttpErrorResponse } from '@angular/common/http';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { Api } from '../../api/api';
import { FoundationsResponse } from '../../api/models/foundations-response';
import { Foundations, foundationsOf } from './foundations';
import { answerWith, Piece } from './foundations-answer.testing';

async function loadedWith(answer: () => Promise<FoundationsResponse>): Promise<Foundations> {
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: { invoke: answer } }] });
  const foundations = TestBed.runInInjectionContext(() => foundationsOf(signal({ id: 's' })));
  TestBed.tick();
  await new Promise((settled) => setTimeout(settled));
  return foundations;
}

const holding = (...pieces: Piece[]) => loadedWith(() => Promise.resolve(answerWith(pieces)));

async function outlineOf(piece: Piece): Promise<[number, number][]> {
  const [slab] = (await holding(piece)).fromAbove();
  const [outline] = slab.outlines();
  return outline.map(({ x, y }) => [Math.round(x), Math.round(y)]);
}

const extent = (outline: [number, number][]) => ({
  x: [Math.min(...outline.map(([x]) => x)), Math.max(...outline.map(([x]) => x))],
  y: [Math.min(...outline.map(([, y]) => y)), Math.max(...outline.map(([, y]) => y))],
});

const signedArea = (outline: [number, number][]) =>
  outline.reduce((sum, [x, y], i) => {
    const [nextX, nextY] = outline[(i + 1) % outline.length];
    return sum + (x * nextY - nextX * y) / 2;
  }, 0);

describe('A foundation from above', () => {
  it('covers its size around its place', async () => {
    const outline = await outlineOf({ size: [800, 800, 400], at: [1000, 2000, 300] });

    expect(outline).toHaveLength(4);
    expect(extent(outline)).toEqual({ x: [600, 1400], y: [1600, 2400] });
  });

  it('turns with its rotation', async () => {
    const outline = await outlineOf({ size: [400, 800, 100], turned: 'quarter' });

    expect(extent(outline)).toEqual({ x: [-400, 400], y: [-200, 200] });
  });

  it('shows its side too when it is tilted', async () => {
    const outline = await outlineOf({ size: [800, 800, 400], turned: 'tiltedDownTowardsX' });

    expect(extent(outline)).toEqual({ x: [-446, 446], y: [-400, 400] });
  });

  it('as a tilted ramp, shows no side where the ramp is thin', async () => {
    const outline = await outlineOf({
      of: 'ramp',
      size: [800, 800, 400],
      turned: 'tiltedDownTowardsX',
    });

    expect(extent(outline)).toEqual({ x: [-446, 246], y: [-400, 400] });
  });

  it('is a quarter circle around -X, -Y for an outer corner extension', async () => {
    const outline = await outlineOf({ of: 'outerCornerExtension', size: [400, 400, 100] });

    expect(outline).toContainEqual([-200, -200]);
    const round = outline.filter(([x, y]) => x !== -200 || y !== -200);
    for (const [x, y] of round) expect(Math.hypot(x + 200, y + 200)).toBeCloseTo(400, -1);
    expect(round.length).toBeGreaterThan(6);
  });

  it('is a quarter circle of 8 m for an outer corner quarter pipe', async () => {
    const outline = await outlineOf({ of: 'outerCornerQuarterPipe', size: [800, 800, 400] });

    expect(extent(outline)).toEqual({ x: [-400, 400], y: [-400, 400] });
    expect(signedArea(outline) / 1e4).toBeCloseTo(16 * Math.PI, 0);
  });

  it('leaves out a quarter circle of 4 m at +X, +Y for an inner corner extension', async () => {
    const outline = await outlineOf({ of: 'innerCornerExtension', size: [800, 800, 100] });

    expect(outline).not.toContainEqual([400, 400]);
    expect(outline).toContainEqual([400, 0]);
    expect(outline).toContainEqual([0, 400]);
    expect(signedArea(outline) / 1e4).toBeCloseTo(64 - 4 * Math.PI, 0);
  });

  it('runs the same way round upside down, so that overlapping ones never cut a hole', async () => {
    for (const of of ['flat', 'outerCornerExtension', 'innerCornerExtension'] as const) {
      TestBed.resetTestingModule();
      expect(signedArea(await outlineOf({ of, turned: 'upsideDown' }))).toBeGreaterThan(0);
    }
  });
});

describe('The slabs from above', () => {
  const westEndsOf = async (slabTops: number[], pieces: Piece[]) => {
    const foundations = await loadedWith(() => Promise.resolve(answerWith(pieces, { slabTops })));
    return foundations
      .fromAbove()
      .map((slab) => slab.outlines().map((outline) => Math.min(...outline.map(({ x }) => x))));
  };

  it('come lowest first, each with its own pieces', async () => {
    expect(
      await westEndsOf(
        [50, 1050],
        [
          { at: [400, 0, 1000], slab: 1 },
          { at: [400, 0, 0], slab: 0 },
          { at: [1200, 0, 1000], slab: 1 },
        ],
      ),
    ).toEqual([[0], [0, 800]]);
  });

  it('keep the number the snapshot gives them, and foundations without a slab have none', async () => {
    const pieces: Piece[] = [
      { at: [400, 0, 1000], slab: 0 },
      { at: [400, 0, 0], slab: 1 },
      { of: 'quarterPipe', size: [800, 800, 400], at: [5400, 0, 2000], slab: null },
    ];
    const foundations = await loadedWith(() =>
      Promise.resolve(answerWith(pieces, { slabTops: [1050, 50] })),
    );

    expect(foundations.fromAbove().map(({ slab }) => slab)).toEqual([1, 0, null]);
  });

  it('have a foundation without a slab between them by the height the snapshot gives each slab, whatever its foundations are', async () => {
    expect(
      await westEndsOf(
        [50, 1350],
        [
          { of: 'ramp', size: [800, 800, 4000], at: [400, 0, 2000], slab: 0 },
          { at: [1200, 0, 0], turned: 'upsideDown', slab: 0 },
          { of: 'ramp', size: [800, 800, 4000], at: [400, 0, -700], slab: 1 },
          { of: 'quarterPipe', size: [800, 800, 400], at: [5400, 0, 1000], slab: null },
        ],
      ),
    ).toEqual([[0, 800], [5000], [0]]);
  });
});

describe('The edge of a slab from above', () => {
  const metres = async (...pieces: Piece[]) => {
    const [slab] = (await holding(...pieces)).fromAbove();
    return (
      slab.edge().reduce((sum, [from, to]) => sum + Math.hypot(to.x - from.x, to.y - from.y), 0) /
      100
    );
  };

  it('runs around its foundations, not between two that meet', async () => {
    expect(await metres({ at: [0, 0, 0] }, { at: [800, 0, 0] })).toBeCloseTo(48);
  });

  it('runs between no two that lie up to 5 cm apart or are turned another way round', async () => {
    expect(await metres({ at: [0, 0, 0] }, { at: [804, 0, 0], turned: 'quarter' })).toBeCloseTo(48);
  });

  it('runs between no whole foundation and the two halves against it', async () => {
    const half: Piece = { size: [400, 400, 100] };
    expect(
      await metres(
        { at: [0, 0, 0] },
        { ...half, at: [600, -200, 0] },
        { ...half, at: [600, 200, 0] },
      ),
    ).toBeCloseTo(40);
  });

  it.each([
    [100, 50],
    [200, 52],
    [400, 56],
    [750, 63],
  ])('runs only where two foundations %i cm out of line do not meet', async (shift, around) => {
    expect(await metres({ at: [0, 0, 0] }, { at: [800, shift, 0] })).toBeCloseTo(around);
  });

  it('runs around two foundations at the same place as around one', async () => {
    expect(await metres({ at: [0, 0, 0] }, { at: [0, 0, 0] })).toBeCloseTo(32);
    TestBed.resetTestingModule();
    expect(await metres({ at: [0, 0, 0] }, { at: [2, 0, 0] }, { at: [800, 0, 0] })).toBeCloseTo(48);
  });

  it('runs around a hole too', async () => {
    const around = [-800, 0, 800].flatMap((x) => [-800, 0, 800].map((y) => ({ x, y })));
    const ring = around.filter(({ x, y }) => x !== 0 || y !== 0);

    expect(await metres(...ring.map(({ x, y }): Piece => ({ at: [x, y, 0] })))).toBeCloseTo(128);
  });
});

describe('What a snapshot says about its foundations', () => {
  const said = async (answer: FoundationsResponse) => {
    const foundations = await loadedWith(() => Promise.resolve(answer));
    expect(foundations.fromAbove()).toEqual([]);
    return foundations.missing();
  };

  it('is to import the save again, when it was imported before foundations were read', async () => {
    expect(await said(answerWith([], { status: 'olderSnapshot' }))).toMatch(
      /Import the save again to see/,
    );
  });

  it('is to import the game data first, when the Catalog knew no foundations', async () => {
    expect(await said(answerWith([], { status: 'unknownToTheCatalog' }))).toMatch(
      /Import the game data in the Catalog first, and then the save again/,
    );
  });

  it('is nothing in a world without foundations', async () => {
    expect(await said(answerWith([]))).toBeNull();
  });

  it('is that they could not be loaded, when the answer fails', async () => {
    const foundations = await loadedWith(() =>
      Promise.reject(new HttpErrorResponse({ status: 500, error: { title: 'No database' } })),
    );

    expect(foundations.fromAbove()).toEqual([]);
    expect(foundations.missing()).toMatch(/^The foundations couldn't be loaded: /);
  });
});

describe('The underside of a slab', () => {
  it('is that of its thinnest foundation, whatever ramp goes with it', async () => {
    const foundations = await holding(
      { size: [800, 800, 400], at: [0, 0, -200] },
      { size: [800, 800, 100], at: [800, 0, -50] },
      { of: 'ramp', size: [800, 800, 50], at: [1600, 0, -25] },
    );

    expect(foundations.undersideOf(0)).toBe(-100);
  });

  it('is not known for a slab without flat foundations', async () => {
    expect((await holding({ of: 'invertedRamp' })).undersideOf(0)).toBeUndefined();
  });
});
