import {
  cardPlace,
  choicesTop,
  choosableAsFactoryMachine,
  inBox,
  isTap,
  rectBetween,
  toggle,
} from './selection';

describe('selecting machines for a factory (BR-W2)', () => {
  describe('what can be chosen as one of its machines', () => {
    it('is a machine', () => {
      expect(choosableAsFactoryMachine({ kind: 'machine' })).toBe(true);
    });

    it('is a generator', () => {
      expect(choosableAsFactoryMachine({ kind: 'consumer', isGenerator: true })).toBe(true);
    });

    it('is no other consumer, no provider and no logistics', () => {
      expect(choosableAsFactoryMachine({ kind: 'consumer', isGenerator: false })).toBe(false);
      expect(choosableAsFactoryMachine({ kind: 'provider' })).toBe(false);
      expect(choosableAsFactoryMachine({ kind: 'logistics' })).toBe(false);
    });

    it('is nothing when nothing is there', () => {
      expect(choosableAsFactoryMachine(undefined)).toBe(false);
    });
  });

  describe('a click', () => {
    it('adds a machine that is not selected yet', () => {
      expect([...toggle(new Set(['a']), 'b')]).toEqual(['a', 'b']);
    });

    it('takes out a machine that is selected', () => {
      expect([...toggle(new Set(['a', 'b']), 'a')]).toEqual(['b']);
    });

    it('leaves the selection it started from as it was', () => {
      const before = new Set(['a']);
      toggle(before, 'b');

      expect([...before]).toEqual(['a']);
    });
  });

  describe('a finger let go of on a touch screen, selecting', () => {
    it('is a tap when it moved no more than a click may, so the machine under it is added or taken out', () => {
      expect(isTap({ left: 100, top: 100, right: 102, bottom: 103 })).toBe(true);
    });

    it('is a box when it moved further, either way', () => {
      expect(isTap({ left: 100, top: 100, right: 105, bottom: 100 })).toBe(false);
      expect(isTap({ left: 100, top: 100, right: 100, bottom: 105 })).toBe(false);
    });
  });

  describe('what to do with a box drawn by touch, offered beside it', () => {
    const seen = { left: 0, top: 0, right: 800, bottom: 500 };

    it('stands just below the box, where the finger let go', () => {
      expect(choicesTop({ left: 50, top: 100, right: 200, bottom: 300 }, seen)).toBe(308);
    });

    it('stands above the box when there is no room below it', () => {
      expect(choicesTop({ left: 50, top: 200, right: 200, bottom: 460 }, seen)).toBe(136);
    });

    it('counts only the part of the view in sight: below that, the choices would lie off the screen', () => {
      const scrolled = { ...seen, bottom: 400 };

      expect(choicesTop({ left: 50, top: 150, right: 200, bottom: 380 }, scrolled)).toBe(86);
    });

    it('counts only the part in sight at the top too, as when the view lies partly under the toolbar', () => {
      const under = { ...seen, top: 120 };

      expect(choicesTop({ left: 50, top: 150, right: 200, bottom: 470 }, under)).toBe(128);
    });

    it('stands on the side with more room, inside what is in sight, when there is room on neither side', () => {
      expect(choicesTop({ left: 50, top: 40, right: 200, bottom: 470 }, seen)).toBe(8);
      expect(choicesTop({ left: 50, top: 20, right: 200, bottom: 450 }, seen)).toBe(436);
    });
  });

  describe('a box dragged on screen', () => {
    it('is the same whichever corner the drag starts from', () => {
      expect(rectBetween({ x: 300, y: 50 }, { x: 100, y: 200 })).toEqual({
        left: 100,
        top: 50,
        right: 300,
        bottom: 200,
      });
    });

    const box = { left: 100, top: 100, right: 200, bottom: 200 };
    const onScreen = [
      { id: 'inside', x: 150, y: 150 },
      { id: 'on-the-edge', x: 200, y: 100 },
      { id: 'outside', x: 250, y: 150 },
    ];

    it('takes in every machine whose middle lies inside it, edges included', () => {
      expect(inBox(onScreen, box)).toEqual(['inside', 'on-the-edge']);
    });
  });
});

describe('the card of a lit-up risk, beside the pointer where the view is seen', () => {
  const seen = { left: 0, top: 0, right: 800, bottom: 600 };
  const width = 280;

  it('opens right of and below a pointer with room there', () => {
    expect(cardPlace({ x: 100, y: 100 }, seen, width)).toEqual({ left: 112, above: false });
  });

  it('opens left of a pointer with no room right of it, as under a tab lying over the view', () => {
    const underTab = { ...seen, right: 400 };
    expect(cardPlace({ x: 300, y: 100 }, underTab, width)).toEqual({ left: 8, above: false });
  });

  it('opens above a pointer in the lower half of the seen view', () => {
    expect(cardPlace({ x: 100, y: 400 }, seen, width).above).toBe(true);
  });

  it('keeps inside the seen view when there is room on neither side', () => {
    expect(cardPlace({ x: 150, y: 100 }, { ...seen, right: 300 }, width).left).toBe(
      300 - 8 - width,
    );
  });
});
