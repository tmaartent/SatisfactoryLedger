import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { removeMapWorkingAroundLeafletAnimations } from '../map/leaflet-animations-workaround';
import { everythingFromAbove, ShownFromAbove } from '../shown/what-is-shown';
import { foundationsOnTheMap, OwnSlabs } from './foundations-on-the-map';
import { SlabFromAbove } from './slabs-from-above';

interface Stroke {
  did: 'stroke' | 'fill';
  slab: string;
  strength: number;
  colour: string;
  width: number;
  on: HTMLCanvasElement;
}

let pathsMade = 0;

class PathThatRemembersWhereItStarts {
  readonly start: string;
  constructor(svg: string) {
    pathsMade++;
    this.start = /^M([^LZ]*)/.exec(svg)![1];
  }
}

const drawn: Stroke[] = [];
const contextOf = (on: HTMLCanvasElement) => ({
  globalAlpha: 1,
  strokeStyle: '',
  fillStyle: '',
  lineWidth: 0,
  setTransform: () => undefined,
  stroke({ start }: PathThatRemembersWhereItStarts) {
    const { globalAlpha: strength, strokeStyle: colour, lineWidth: width } = this;
    drawn.push({ did: 'stroke', slab: start, strength, colour, width, on });
  },
  fill({ start }: PathThatRemembersWhereItStarts) {
    const { globalAlpha: strength, fillStyle: colour } = this;
    drawn.push({ did: 'fill', slab: start, strength, colour, width: 0, on });
  },
});

const maps: L.Map[] = [];

beforeEach(() => {
  drawn.length = 0;
  pathsMade = 0;
  vi.stubGlobal('Path2D', PathThatRemembersWhereItStarts);
  const contexts = new Map<HTMLCanvasElement, unknown>();
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockImplementation(function (
    this: HTMLCanvasElement,
  ) {
    if (!contexts.has(this)) contexts.set(this, contextOf(this));
    // eslint-disable-next-line @typescript-eslint/consistent-type-assertions
    return contexts.get(this) as CanvasRenderingContext2D;
  });
});

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletAnimations(map);
    container.remove();
  }
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

function mapAt(zoom: number): L.Map {
  const container = document.createElement('div');
  Object.defineProperties(container, { clientWidth: { value: 800 }, clientHeight: { value: 600 } });
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple, minZoom: -6, zoomAnimation: false });
  maps.push(map.setView([0, 0], zoom));
  return map;
}

const slabAt = (x: number, y: number, slab: number | null = null): SlabFromAbove => {
  const outline = [
    { x, y, z: 0 },
    { x: x + 800, y, z: 0 },
    { x: x + 800, y: y + 800, z: 0 },
    { x, y: y + 800, z: 0 },
  ];
  return {
    slab,
    top: x,
    outlines: () => [outline],
    edge: () => outline.map((corner, index) => [corner, outline[(index + 1) % outline.length]]),
  };
};

const canvasOn = (map: L.Map) => map.getPane('foundations')?.querySelector('canvas');

function shownOn(
  map: L.Map,
  slabs: readonly SlabFromAbove[],
  highlighted: () => OwnSlabs | null = () => null,
  whatIsShown: () => ShownFromAbove = () => everythingFromAbove,
  layerIsShown: () => boolean = () => true,
) {
  const fromAbove = signal(slabs);
  TestBed.runInInjectionContext(() =>
    foundationsOnTheMap({ fromAbove }, highlighted, whatIsShown, layerIsShown),
  ).attach(map);
  TestBed.tick();
  return fromAbove;
}

describe('The foundations on the map', () => {
  it('are taken off while the open tab hides them, and come back without being drawn anew', () => {
    const map = mapAt(-4);
    const layerIsShown = signal(false);
    shownOn(map, [slabAt(0, 0)], undefined, undefined, layerIsShown);
    const pane = map.getPane('foundations');
    expect(pane?.style.display).toBe('none');
    const canvas = canvasOn(map);

    layerIsShown.set(true);
    TestBed.tick();

    expect(pane?.style.display).toBe('');
    expect(canvasOn(map)).toBe(canvas);
  });

  it('draw the slabs in their order, so the last covers the ones before, each edge under its own fill', () => {
    shownOn(mapAt(-4), [slabAt(0, 0), slabAt(400, 0)]);

    expect(drawn.map(({ did, slab }) => `${did} ${slab}`)).toEqual([
      'stroke 0 0',
      'fill 0 0',
      'stroke 400 0',
      'fill 400 0',
    ]);
  });

  it('have no grid while a foundation is smaller than 6 pixels, a quarter of it at 8, and all of it from 14, fainter than the edge', () => {
    const strokesOverTheFillAt = (pixelsPerFoundation: number) => {
      drawn.length = 0;
      shownOn(mapAt(Math.log2(pixelsPerFoundation / 8)), [slabAt(0, 0)]);
      return drawn.slice(2).map(({ strength }) => strength);
    };
    const [whole] = strokesOverTheFillAt(16);

    expect(strokesOverTheFillAt(4)).toEqual([]);
    expect(strokesOverTheFillAt(8)).toEqual([whole / 4]);
    expect(strokesOverTheFillAt(64)).toEqual([whole]);
    expect(whole).toBeLessThan(1);
  });

  it('leave out the slabs out of view, until the map moves to them', () => {
    const map = mapAt(0);
    shownOn(map, [slabAt(0, 0), slabAt(1_000_000, 0)]);
    expect(new Set(drawn.map(({ slab }) => slab))).toEqual(new Set(['0 0']));

    drawn.length = 0;
    map.setView([0, 10_000], 0, { animate: false });
    expect(new Set(drawn.map(({ slab }) => slab))).toEqual(new Set(['1000000 0']));
  });

  it('lie above the map picture and below the buildings, and take no clicks', () => {
    const map = mapAt(0);
    shownOn(map, [slabAt(0, 0)]);

    const pane = map.getPane('foundations')!;
    expect(pane.parentElement).toBe(map.getPane('overlayPane'));
    const [pictureOfLeaflet, canvasOfLeaflet] = [1, 100];
    expect(Number(pane.style.zIndex)).toBeGreaterThan(pictureOfLeaflet);
    expect(Number(pane.style.zIndex)).toBeLessThan(canvasOfLeaflet);
    expect(pane.style.pointerEvents).toBe('none');
  });

  describe('of a world so large that each slab takes a frame', () => {
    const frames = new Map<number, () => void>();
    const nextFrame = () => {
      const now = [...frames.values()];
      frames.clear();
      for (const draw of now) draw();
    };
    const slabsDrawn = () => drawn.filter(({ did }) => did === 'fill').map(({ slab }) => slab);

    beforeEach(() => {
      frames.clear();
      let [now, asked] = [0, 0];
      vi.spyOn(performance, 'now').mockImplementation(() => (now += 1000));
      vi.stubGlobal('requestAnimationFrame', (draw: () => void) => {
        frames.set(++asked, draw);
        return asked;
      });
      vi.stubGlobal('cancelAnimationFrame', (frame: number) => frames.delete(frame));
    });

    it('come in slab by slab from the lowest up, so the map never stands still for them', () => {
      shownOn(mapAt(-4), [slabAt(0, 0), slabAt(400, 0), slabAt(800, 0)]);
      expect(slabsDrawn()).toEqual(['0 0']);

      nextFrame();
      expect(slabsDrawn()).toEqual(['0 0', '400 0']);

      nextFrame();
      expect(slabsDrawn()).toEqual(['0 0', '400 0', '800 0']);
      expect(frames.size).toBe(0);
    });

    it('keep the ones already in while the map moves, and go on with the rest', () => {
      const map = mapAt(-4);
      shownOn(map, [slabAt(0, 0), slabAt(400, 0)]);
      drawn.length = 0;

      map.setView([1, 1], -4, { animate: false });
      expect(slabsDrawn()).toEqual(['0 0']);

      nextFrame();
      expect(slabsDrawn()).toEqual(['0 0', '400 0']);
    });

    it('stop coming in when another snapshot replaces them, or the page closes', () => {
      const slabs = shownOn(mapAt(-4), [slabAt(0, 0), slabAt(400, 0)]);
      slabs.set([slabAt(800, 0), slabAt(1200, 0)]);
      TestBed.tick();
      drawn.length = 0;

      nextFrame();
      expect(slabsDrawn()).toEqual(['1200 0']);

      slabs.set([slabAt(0, 0), slabAt(400, 0)]);
      TestBed.tick();
      TestBed.resetTestingModule();
      expect(frames.size).toBe(0);
    });
  });

  describe('with a factory highlighted (BR-W15)', () => {
    const pink = '#ff4081';
    const three = [slabAt(0, 0, 0), slabAt(400, 0, 1), slabAt(800, 0, 2)];
    const canvases = (map: L.Map) => [...map.getPane('foundations')!.querySelectorAll('canvas')];
    const slabsOn = (canvas: HTMLCanvasElement) =>
      drawn.filter(({ did, on }) => did === 'fill' && on === canvas).map(({ slab }) => slab);
    const highlightedOn = (map: L.Map) => {
      const highlighted = signal<OwnSlabs | null>(null);
      const shown = signal(everythingFromAbove);
      const slabs = shownOn(map, three, highlighted, shown);
      const highlight = (...own: number[]) => {
        drawn.length = 0;
        highlighted.set(own.length > 0 ? { slabs: new Set(own), colour: pink } : null);
        TestBed.tick();
      };
      return { slabs, highlight, shown };
    };

    it("have the factory's own slabs above the others, less faint and with a wider edge in its colour", () => {
      const map = mapAt(-4);
      const { highlight } = highlightedOn(map);
      const [edgeOfAnother] = drawn;

      highlight(1);

      const [others, own] = canvases(map);
      expect([slabsOn(others), slabsOn(own)]).toEqual([['0 0', '800 0'], ['400 0']]);
      expect(Number(own.style.opacity)).toBeGreaterThan(Number(others.style.opacity));
      const [edge] = drawn.filter(({ on }) => on === own);
      expect(edge.colour).toBe(pink);
      expect(edge.width).toBeGreaterThan(edgeOfAnother.width);
      expect(drawn.filter(({ on, colour }) => on === others && colour === pink)).toEqual([]);
    });

    it('are painted from the slabs already made, and as before once nothing is highlighted', () => {
      const map = mapAt(-4);
      const { highlight } = highlightedOn(map);
      const before = [...drawn];
      const made = pathsMade;

      highlight(1);
      highlight(2);
      highlight();

      expect(pathsMade).toBe(made);
      expect(canvases(map)).toHaveLength(1);
      expect(drawn).toEqual(before);
    });

    it('leave out its slabs on a hidden floor (BR-W16), painting only its own again, and those of others stay', () => {
      const map = mapAt(-4);
      const { slabs, highlight, shown } = highlightedOn(map);
      highlight(0, 1);
      const made = pathsMade;
      const show = (next: ShownFromAbove) => {
        drawn.length = 0;
        shown.set(next);
        TestBed.tick();
        return canvases(map).map(slabsOn);
      };
      const noneAbove200 = {
        ...everythingFromAbove,
        slab: ({ top }: { top: number }) => top < 200,
      };

      expect(show(noneAbove200)).toEqual([[], ['0 0']]);
      expect(show(everythingFromAbove)).toEqual([[], ['0 0', '400 0']]);
      expect(pathsMade).toBe(made);

      show(noneAbove200);
      drawn.length = 0;
      slabs.set([...three]);
      TestBed.tick();
      expect(canvases(map).map(slabsOn)).toEqual([['800 0'], ['0 0']]);
    });

    it('come in on the right side when the slabs arrive after the highlight', () => {
      const map = mapAt(-4);
      const { slabs, highlight } = highlightedOn(map);
      slabs.set([]);
      TestBed.tick();
      highlight(1);

      slabs.set(three);
      TestBed.tick();

      const [others, own] = canvases(map);
      expect([slabsOn(others), slabsOn(own)]).toEqual([['0 0', '800 0'], ['400 0']]);
    });
  });

  it('put nothing on the map without foundations, and are drawn once they arrive', () => {
    const map = mapAt(0);
    const slabs = shownOn(map, []);
    expect(canvasOn(map)).toBeNull();

    slabs.set([slabAt(0, 0)]);
    TestBed.tick();
    expect(canvasOn(map)).not.toBeNull();
    expect(drawn).not.toEqual([]);

    slabs.set([]);
    TestBed.tick();
    expect(canvasOn(map)).toBeNull();
  });
});
