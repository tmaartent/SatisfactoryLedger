import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { foundationsOnTheMap } from './foundations-on-the-map';
import { SlabFromAbove } from './slabs-from-above';

interface Stroke {
  did: 'stroke' | 'fill';
  slab: string;
  strength: number;
}

class PathThatRemembersWhereItStarts {
  readonly start: string;
  constructor(svg: string) {
    this.start = /^M([^LZ]*)/.exec(svg)![1];
  }
}

const drawn: Stroke[] = [];
const context = {
  globalAlpha: 1,
  setTransform: () => undefined,
  stroke({ start }: PathThatRemembersWhereItStarts) {
    drawn.push({ did: 'stroke', slab: start, strength: this.globalAlpha });
  },
  fill({ start }: PathThatRemembersWhereItStarts) {
    drawn.push({ did: 'fill', slab: start, strength: this.globalAlpha });
  },
};

const maps: L.Map[] = [];

beforeEach(() => {
  drawn.length = 0;
  vi.stubGlobal('Path2D', PathThatRemembersWhereItStarts);
  const contextThatRemembersWhatItDrew: unknown = context;
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(
    // eslint-disable-next-line @typescript-eslint/consistent-type-assertions
    contextThatRemembersWhatItDrew as CanvasRenderingContext2D,
  );
});

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletZoomTimer(map);
    container.remove();
  }
});

function mapAt(zoom: number): L.Map {
  const container = document.createElement('div');
  Object.defineProperties(container, { clientWidth: { value: 800 }, clientHeight: { value: 600 } });
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple, minZoom: -6, zoomAnimation: false });
  maps.push(map.setView([0, 0], zoom));
  return map;
}

const slabAt = (x: number, y: number): SlabFromAbove => {
  const outline = [
    { x: 0, y: 0 },
    { x: 800, y: 0 },
    { x: 800, y: 800 },
    { x: 0, y: 800 },
  ];
  const corners = outline.map((corner) => ({ x: x + corner.x, y: y + corner.y }));
  return {
    pieces: [{ x, y, outline }],
    edge: () => corners.map((corner, index) => [corner, corners[(index + 1) % corners.length]]),
  };
};

const canvasOn = (map: L.Map) => map.getPane('foundations')?.querySelector('canvas');

function shownOn(map: L.Map, slabs: readonly SlabFromAbove[]) {
  const fromAbove = signal(slabs);
  TestBed.runInInjectionContext(() => foundationsOnTheMap({ fromAbove })).attach(map);
  TestBed.tick();
  return fromAbove;
}

describe('The foundations on the map', () => {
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
