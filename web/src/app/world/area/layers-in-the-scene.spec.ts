import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as THREE from 'three';

import { stageFromAbove } from '../stage/stage-from-above.testing';
import { PressedPiece } from './area-in-the-scene';
import { everything } from '../shown/what-is-shown';
import { Cuts, showWhole } from './cuts';
import { layersInTheScene, LitInTheScene, NamedPieces, SceneLayer } from './layers-in-the-scene';

const slab = (x: number, height: number) => {
  const mesh = new THREE.Mesh(new THREE.BoxGeometry(10, 1, 10));
  mesh.position.set(x + 0.3, height, 0.2);
  return mesh;
};

const named = (inTheHint: string[], toSee = 'what it is'): NamedPieces => ({
  inTheHint,
  inTheInfo: `a ${inTheHint.join(' or ')}`,
  toSee,
});

function aLayer(name: string, height: number, at = { piece: 0, lit: 100 }) {
  const group = new THREE.Group();
  const piece = slab(at.piece, height);
  const litPiece = slab(at.lit, height);
  group.add(piece, litPiece);
  const picked = signal<string | null>(null);
  const lit = signal<LitInTheScene | null>(null);
  const dispose = vi.fn();
  const names = signal<readonly NamedPieces[]>([named([name])]);
  const layer: SceneLayer<string, string> = {
    drawing: [{ group, dispose }],
    pieces: {
      pressable: () => [piece],
      pickAt: () => () => picked.set(name),
      letGo: () => picked.set(null),
      names,
      pressed: picked,
    },
    lit,
    card: signal(`card of ${name}`),
  };
  const light = (what: string | null) =>
    lit.set(
      what === null
        ? null
        : { what, bounds: new THREE.Box3().setFromObject(litPiece), pointerOver: [litPiece] },
    );
  return { layer, group, picked, names, light, dispose };
}

function inTheScene(...layers: SceneLayer<string, string>[]) {
  const from = stageFromAbove();
  const cuts = new Cuts();
  const cutAt = (metres: number) =>
    cuts.toRanges([{ from: -Infinity, to: metres * 100 }], everything.ranges);
  const framed = signal(true);
  const defining = signal(false);
  const frame = vi.fn<(box: THREE.Box3) => void>();
  const picked = vi.fn();
  const area = {
    cuts,
    framed,
    hitBy: vi.fn<() => PressedPiece | null>(() => null),
    letGo: vi.fn(),
    selected: signal<object | null>(null),
    selectedConveyor: signal<object | null>(null),
    names: [named(['building'], 'its recipe'), named(['belt', 'pipe'], "what's on it")],
  };
  const inScene = TestBed.runInInjectionContext(() =>
    layersInTheScene({
      layers,
      area,
      defining,
      frame,
      seen: () => ({ left: 0, top: 0, right: 1000, bottom: 600 }),
      picked,
    }),
  );
  inScene.attach(from.stage);
  TestBed.tick();
  return { inScene, from, cutAt, framed, defining, frame, picked, area };
}

describe('the layers of the 3D view', () => {
  it('stand in the scene, and are disposed together', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { inScene, from } = inTheScene(low.layer, high.layer);
    expect(from.scene.children).toEqual([low.group, high.group]);

    inScene.dispose();

    expect(low.dispose).toHaveBeenCalledOnce();
    expect(high.dispose).toHaveBeenCalledOnce();
  });
});

describe('framing what a layer lights', () => {
  it('happens once, also when it is drawn again, and again for the next', () => {
    const low = aLayer('low', 10);
    const { frame } = inTheScene(low.layer);

    low.light('a risk');
    TestBed.tick();
    low.light('a risk');
    TestBed.tick();
    expect(frame).toHaveBeenCalledOnce();
    expect(frame.mock.calls[0][0].min.x).toBeCloseTo(95.3);

    low.light('another risk');
    TestBed.tick();
    expect(frame).toHaveBeenCalledTimes(2);
  });

  it('happens again for what was let go and lit once more', () => {
    const low = aLayer('low', 10);
    const { frame } = inTheScene(low.layer);

    for (const what of ['a risk', null, 'a risk']) {
      low.light(what);
      TestBed.tick();
    }

    expect(frame).toHaveBeenCalledTimes(2);
  });

  it('waits until the area itself is framed', () => {
    const low = aLayer('low', 10);
    const { frame, framed } = inTheScene(low.layer);
    framed.set(false);
    low.light('a risk');
    TestBed.tick();
    expect(frame).not.toHaveBeenCalled();

    framed.set(true);
    TestBed.tick();
    expect(frame).toHaveBeenCalledOnce();
  });

  it('is counted per layer, so lighting one leaves the other as framed', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20, { piece: 0, lit: 200 })];
    const { frame } = inTheScene(low.layer, high.layer);
    low.light('a risk');
    TestBed.tick();

    high.light('a route');
    TestBed.tick();

    expect(frame).toHaveBeenCalledTimes(2);
    expect(frame.mock.calls[1][0].min.x).toBeCloseTo(195.3);
  });
});

describe('pressing in the 3D view', () => {
  it('picks the piece nearest to the camera and lets go of every other', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { from, area, picked } = inTheScene(low.layer, high.layer);
    low.picked.set('an earlier pick');

    from.press(0);

    expect(high.picked()).toBe('high');
    expect(low.picked()).toBeNull();
    expect(area.letGo).toHaveBeenCalledOnce();
    expect(picked).toHaveBeenCalledOnce();
  });

  it("picks the area's building when it stands in front, and a layer's piece when that does", () => {
    const low = aLayer('low', 10);
    const { from, area, picked } = inTheScene(low.layer);
    const building = { metresFromCamera: 50, pick: vi.fn() };
    area.hitBy.mockReturnValue(building);
    low.picked.set('an earlier pick');

    from.press(0);
    expect(building.pick).toHaveBeenCalledOnce();
    expect(area.letGo).not.toHaveBeenCalled();
    expect(low.picked()).toBeNull();
    expect(picked).toHaveBeenCalledOnce();

    building.metresFromCamera = 95;
    from.press(0);
    expect(building.pick).toHaveBeenCalledOnce();
    expect(low.picked()).toBe('low');
  });

  it('lets go of everything where it hits nothing', () => {
    const low = aLayer('low', 10);
    const { from, area, picked } = inTheScene(low.layer);
    from.press(0);
    picked.mockClear();

    from.press(50);

    expect(low.picked()).toBeNull();
    expect(area.letGo).toHaveBeenCalled();
    expect(picked).not.toHaveBeenCalled();
  });

  it('goes through a piece the clips cut away to the one below', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { from, cutAt } = inTheScene(low.layer, high.layer);
    cutAt(15);

    from.press(0);
    expect(low.picked()).toBe('low');
    expect(high.picked()).toBeNull();

    cutAt(5);
    from.press(0);
    expect(low.picked()).toBeNull();
  });

  it('hits a piece where it stands now, also when it moved since the last render', () => {
    const low = aLayer('low', 10);
    const { from } = inTheScene(low.layer);
    from.press(0);
    low.group.position.x = 40;

    from.press(40);

    expect(low.picked()).toBe('low');
  });

  it("reaches only the area's machines while a factory is being defined", () => {
    const high = aLayer('high', 20);
    const { from, area, defining } = inTheScene(high.layer);
    const machine = { metresFromCamera: 95, pick: vi.fn() };
    area.hitBy.mockReturnValue(machine);
    defining.set(true);

    from.press(0);

    expect(high.picked()).toBeNull();
    expect(machine.pick).toHaveBeenCalledOnce();
  });
});

describe('a layer that only blocks a press', () => {
  const aFloor = (height: number) => {
    const floor = slab(0, height);
    const group = new THREE.Group().add(floor);
    const layer: SceneLayer<string, string> = {
      drawing: [{ group, dispose: () => undefined }],
      blocks: () => [floor],
      lit: signal(null),
    };
    return layer;
  };

  it('stops it before what is behind, picks nothing and leaves the pick as it is', () => {
    const low = aLayer('low', 10);
    const { from, area, picked } = inTheScene(low.layer, aFloor(20));
    low.picked.set('an earlier pick');

    from.press(0);

    expect(low.picked()).toBe('an earlier pick');
    expect(area.letGo).not.toHaveBeenCalled();
    expect(picked).not.toHaveBeenCalled();
  });

  it("leaves what stands in front to be pressed, a layer's piece and the area's building", () => {
    const high = aLayer('high', 20);
    const { from, area } = inTheScene(high.layer, aFloor(10));
    from.press(0);
    expect(high.picked()).toBe('high');

    const building = { metresFromCamera: 50, pick: vi.fn() };
    area.hitBy.mockReturnValue(building);
    from.press(0);
    expect(building.pick).toHaveBeenCalledOnce();
  });

  it('stops a press on a machine behind it also while a factory is being defined', () => {
    const { from, area, defining, picked } = inTheScene(aFloor(20));
    const machine = { metresFromCamera: 95, pick: vi.fn() };
    area.hitBy.mockReturnValue(machine);
    defining.set(true);

    from.press(0);

    expect(machine.pick).not.toHaveBeenCalled();
    expect(picked).not.toHaveBeenCalled();
  });

  it('lets a press through where the clips cut it away', () => {
    const low = aLayer('low', 10);
    const { from, cutAt } = inTheScene(low.layer, aFloor(20));
    cutAt(15);

    from.press(0);

    expect(low.picked()).toBe('low');
  });

  it('stops a press where it is shown whole, past the edge that cuts the lines', () => {
    const low = aLayer('low', 10);
    const floor = aFloor(20);
    const { from, cutAt } = inTheScene(low.layer, floor);
    cutAt(15);
    for (const slab of floor.blocks!()) showWhole(slab, true);

    from.press(0);

    expect(low.picked()).toBeNull();
  });

  it('hides the text of a piece behind it', () => {
    const low = aLayer('low', 10);
    const text = { title: 'low', status: null, lines: [] };
    const layer = { ...low.layer, pieces: { ...low.layer.pieces!, textAt: () => text } };
    const { inScene, from, cutAt } = inTheScene(layer, aFloor(20));

    from.hover(0);
    expect(inScene.text()).toBeNull();

    cutAt(15);
    from.hover(0);
    expect(inScene.text()?.details).toBe(text);
  });
});

describe('what the Info tab says of the pressed piece', () => {
  it("is what the pressed piece's layer says of it", () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { inScene, from } = inTheScene(low.layer, high.layer);
    expect(inScene.pressed()).toBeNull();

    from.press(0);

    expect(inScene.pressed()).toBe('high');
  });

  it("is the first layer's piece when two layers have one pressed", () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { inScene } = inTheScene(low.layer, high.layer);

    high.picked.set('high');
    low.picked.set('low');

    expect(inScene.pressed()).toBe('low');
  });

  it("is the area's building or belt before any layer's piece", () => {
    const low = aLayer('low', 10);
    const { inScene, area } = inTheScene(low.layer);
    low.picked.set('low');

    area.selected.set({ building: 'a smelter' });
    expect(inScene.pressed()).toBe('area');

    area.selected.set(null);
    area.selectedConveyor.set({ conveyor: 'a belt' });
    expect(inScene.pressed()).toBe('area');

    area.selectedConveyor.set(null);
    expect(inScene.pressed()).toBe('low');
  });
});

describe('what can be pressed', () => {
  it("names the area's pieces, then each layer's, in the hint and in the empty Info tab", () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    high.names.set([named(['high path']), named(['high car'], 'its route')]);
    const { inScene } = inTheScene(low.layer, high.layer);

    expect(inScene.canBePressed()).toEqual({
      hint: 'Click a building, belt, pipe, low, high path or high car to see it.',
      info:
        "Click a building to see its recipe; a belt or pipe to see what's on it; " +
        'a low or a high path to see what it is; a high car to see its route.',
    });
  });

  it('follows what a layer shows now, and leaves out a layer without pieces', () => {
    const low = aLayer('low', 10);
    const { inScene } = inTheScene(low.layer, { drawing: [], lit: signal(null) });

    low.names.set([]);

    expect(inScene.canBePressed()).toEqual({
      hint: 'Click a building, belt or pipe to see it.',
      info: "Click a building to see its recipe; a belt or pipe to see what's on it.",
    });
  });
});

describe('the card of what is lit', () => {
  function withALitRisk() {
    const low = aLayer('low', 10);
    const placed = inTheScene(low.layer);
    low.light('a risk');
    TestBed.tick();
    return { low, ...placed };
  }

  it('shows beside the pointer over it, and closes at a pointer elsewhere', () => {
    const { inScene, from } = withALitRisk();

    from.hover(100, 2);
    expect(inScene.card()).toEqual({
      details: 'card of low',
      left: 112,
      top: 2,
      width: 280,
      above: false,
    });

    from.hover(50);
    expect(inScene.card()).toBeNull();
  });

  it('is for the nearest of two lit things under the pointer, whichever layer comes first', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { inScene, from } = inTheScene(low.layer, high.layer);
    low.light('a risk');
    high.light('a route');
    TestBed.tick();

    from.hover(100);
    expect(inScene.card()?.details).toBe('card of high');

    TestBed.resetTestingModule();
    const turned = inTheScene(high.layer, low.layer);
    turned.from.hover(100);
    expect(turned.inScene.card()?.details).toBe('card of high');
  });

  it('is not there for a layer that has none, which leaves the one behind it to show', () => {
    const [low, high] = [aLayer('low', 10), aLayer('high', 20)];
    const { inScene, from } = inTheScene(low.layer, { ...high.layer, card: undefined });
    low.light('a risk');
    high.light('a route');
    TestBed.tick();

    from.hover(100);

    expect(inScene.card()?.details).toBe('card of low');
  });

  it.each([
    ['the pointer leaves', 'leave'],
    ['the pointer is pressed down', 'pressDown'],
    ['the wheel turns', 'turnWheel'],
  ] as const)('closes when %s', (_, act) => {
    const { inScene, from } = withALitRisk();
    from.hover(100);
    expect(inScene.card()).not.toBeNull();

    from[act]();

    expect(inScene.card()).toBeNull();
  });

  it('opens at a tap, which picks nothing, and stays when the finger lifts', () => {
    const { inScene, from, area, picked } = withALitRisk();
    area.hitBy.mockReturnValue({ metresFromCamera: 1, pick: vi.fn() });

    from.press(100, 0, 'touch');
    from.leave('touch');

    expect(inScene.card()?.details).toBe('card of low');
    expect(area.hitBy).not.toHaveBeenCalled();
    expect(picked).not.toHaveBeenCalled();
  });

  it('leaves a mouse press to what stands there', () => {
    const { inScene, from, area } = withALitRisk();
    from.press(100);
    expect(area.hitBy).toHaveBeenCalledOnce();
    expect(inScene.card()).toBeNull();
  });

  it('stays while the same thing is drawn again, and closes once it is let go or another is lit', () => {
    const { low, inScene, from } = withALitRisk();
    from.hover(100);
    low.light('a risk');
    TestBed.tick();
    expect(inScene.card()).not.toBeNull();

    low.light('another risk');
    TestBed.tick();
    expect(inScene.card()).toBeNull();

    from.hover(100);
    low.light(null);
    TestBed.tick();
    expect(inScene.card()).toBeNull();
  });

  it('is not shown while a factory is being defined, and a tap reaches the machines', () => {
    const { inScene, from, area, defining } = withALitRisk();
    from.hover(100);
    defining.set(true);
    expect(inScene.card()).toBeNull();

    from.hover(100);
    from.press(100, 0, 'touch');

    expect(inScene.card()).toBeNull();
    expect(area.hitBy).toHaveBeenCalledOnce();
  });
});

describe('the text of a piece under the pointer', () => {
  const truck = { title: 'a truck', status: null, lines: ['Truck'] };
  const named = (name: string, height: number) => {
    const { layer, ...rest } = aLayer(name, height);
    return { ...rest, layer: { ...layer, pieces: { ...layer.pieces!, textAt: () => truck } } };
  };

  it('shows beside the pointer over it, and closes at a pointer elsewhere', () => {
    const { inScene, from } = inTheScene(named('trucks', 10).layer);

    from.hover(0, 2);
    expect(inScene.text()).toEqual({
      details: truck,
      left: 12,
      top: 2,
      width: 280,
      above: false,
    });
    expect(inScene.card()).toBeNull();

    from.hover(50);
    expect(inScene.text()).toBeNull();
  });

  it('is not there where a building or the piece of another layer stands in front', () => {
    const { inScene, from, area } = inTheScene(named('trucks', 10).layer);
    area.hitBy.mockReturnValue({ metresFromCamera: 50, pick: vi.fn() });
    from.hover(0);
    expect(inScene.text()).toBeNull();

    TestBed.resetTestingModule();
    const below = inTheScene(named('trucks', 10).layer, aLayer('high', 20).layer);
    below.from.hover(0);
    expect(below.inScene.text()).toBeNull();
  });

  it('is not there for a piece the clips cut away', () => {
    const { inScene, from, cutAt } = inTheScene(named('trucks', 10).layer);
    cutAt(5);
    from.hover(0);
    expect(inScene.text()).toBeNull();
  });

  it('gives way to the card of what is lit there', () => {
    const [trucks, risks] = [named('trucks', 20), aLayer('risks', 10, { piece: 200, lit: 0 })];
    const { inScene, from } = inTheScene(trucks.layer, risks.layer);
    risks.light('a risk');
    TestBed.tick();

    from.hover(0);

    expect(inScene.card()?.details).toBe('card of risks');
    expect(inScene.text()).toBeNull();
  });

  it('stays away at a tap, which picks the piece', () => {
    const trucks = named('trucks', 10);
    const { inScene, from } = inTheScene(trucks.layer);

    from.press(0, 0, 'touch');

    expect(trucks.picked()).toBe('trucks');
    expect(inScene.text()).toBeNull();
  });

  it('is not shown while a factory is being defined', () => {
    const { inScene, from, defining } = inTheScene(named('trucks', 10).layer);
    defining.set(true);
    from.hover(0);
    expect(inScene.text()).toBeNull();
  });
});
