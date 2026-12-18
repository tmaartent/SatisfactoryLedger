import { TestBed } from '@angular/core/testing';

import { SidebarTabs } from '../sidebar/sidebar-tabs';
import { ScreenBox, seenPart } from './seen-part';

const placed = (tag: string, at: DOMRect, inside: Element = document.body) => {
  const element = document.createElement(tag);
  vi.spyOn(element, 'getBoundingClientRect').mockReturnValue(at);
  inside.append(element);
  return element;
};

function seenPartOf(view: HTMLElement) {
  const seen = TestBed.runInInjectionContext(() => seenPart(() => view));
  TestBed.tick();
  return seen;
}

let watched: { callback: () => void; elements: Set<Element> }[] = [];
const resized = () => watched.forEach((observer) => observer.callback());
const watching = () => new Set(watched.flatMap((observer) => [...observer.elements]));

beforeEach(() => {
  watched = [];
  vi.stubGlobal('innerHeight', 844);
  vi.stubGlobal(
    'ResizeObserver',
    class {
      private readonly entry: { callback: () => void; elements: Set<Element> };
      constructor(callback: () => void) {
        this.entry = { callback, elements: new Set() };
        watched.push(this.entry);
      }
      observe(element: Element) {
        this.entry.elements.add(element);
      }
      disconnect() {
        this.entry.elements.clear();
      }
    },
  );
});
afterEach(() => {
  document.body.replaceChildren();
  vi.unstubAllGlobals();
});

describe('the seen part of a view', () => {
  it('is all of the view when nothing covers it, measured from its own top left', () => {
    const view = placed('div', new DOMRect(16, 88, 740, 640));

    expect(seenPartOf(view)()).toEqual<ScreenBox>({ left: 0, top: 0, right: 740, bottom: 640 });
  });

  it('is below the toolbar and above the bottom of the window, on a page scrolled partway', () => {
    placed('mat-toolbar', new DOMRect(0, 0, 1280, 64)).className = 'toolbar';
    vi.stubGlobal('innerHeight', 700);
    const view = placed('div', new DOMRect(16, -40, 740, 900));

    expect(seenPartOf(view)()).toEqual<ScreenBox>({ left: 0, top: 104, right: 740, bottom: 740 });
  });

  it('follows the page as it scrolls under the toolbar', () => {
    placed('mat-toolbar', new DOMRect(0, 0, 1280, 64)).className = 'toolbar';
    const view = placed('div', new DOMRect(16, 88, 740, 640));
    const seen = seenPartOf(view);

    vi.spyOn(view, 'getBoundingClientRect').mockReturnValue(new DOMRect(16, -40, 740, 640));
    window.dispatchEvent(new Event('scroll'));

    expect(seen()).toEqual<ScreenBox>({ left: 0, top: 104, right: 740, bottom: 640 });
  });

  describe('beside the sidebar', () => {
    const sidebar = (bar: DOMRect, tab: DOMRect | null) => {
      const element = placed('app-sidebar', bar);
      if (tab) placed('section', tab, element).className = 'tab';
    };
    const phone = () => placed('div', new DOMRect(0, 116, 390, 640));

    it('is above the bar of tabs along the bottom of a phone, with every tab closed', () => {
      sidebar(new DOMRect(0, 680, 390, 164), null);

      expect(seenPartOf(phone())()).toEqual<ScreenBox>({
        left: 0,
        top: 0,
        right: 390,
        bottom: 564,
      });
    });

    it('is above the sheet and the bar under it on a phone, with a tab open', () => {
      sidebar(new DOMRect(0, 436, 390, 408), new DOMRect(0, 436, 390, 300));

      expect(seenPartOf(phone())()).toEqual<ScreenBox>({
        left: 0,
        top: 0,
        right: 390,
        bottom: 320,
      });
    });

    it('is left of the open tab lying over the right of a tablet', () => {
      sidebar(new DOMRect(772, 64, 48, 1116), new DOMRect(432, 64, 340, 1116));
      vi.stubGlobal('innerHeight', 1180);
      const view = placed('div', new DOMRect(16, 136, 740, 984));

      expect(seenPartOf(view)()).toEqual<ScreenBox>({
        left: 0,
        top: 0,
        right: 416,
        bottom: 984,
      });
    });

    it('is all of the view when the sidebar stands beside it', () => {
      sidebar(new DOMRect(1016, 64, 388, 836), new DOMRect(1016, 64, 340, 836));
      vi.stubGlobal('innerHeight', 900);
      const view = placed('div', new DOMRect(16, 136, 984, 764));

      expect(seenPartOf(view)()).toEqual<ScreenBox>({
        left: 0,
        top: 0,
        right: 984,
        bottom: 764,
      });
    });

    it("is all of the view when the bar and the tab together leave too little to show anything in: there's nothing to centre on", () => {
      sidebar(new DOMRect(0, 0, 100, 600), new DOMRect(200, 0, 100, 600));
      const view = placed('div', new DOMRect(0, 0, 300, 600));

      expect(seenPartOf(view)()).toEqual<ScreenBox>({
        left: 0,
        top: 0,
        right: 300,
        bottom: 600,
      });
    });

    it('follows the sidebar as it resizes', () => {
      sidebar(new DOMRect(0, 680, 390, 164), null);
      const seen = seenPartOf(phone());
      expect(seen().bottom).toBe(564);

      vi.spyOn(document.querySelector('app-sidebar')!, 'getBoundingClientRect').mockReturnValue(
        new DOMRect(0, 436, 390, 408),
      );
      resized();

      expect(seen().bottom).toBe(320);
    });

    it('follows the open tab once another tab opens in its place', () => {
      sidebar(new DOMRect(0, 436, 390, 408), new DOMRect(0, 436, 390, 300));
      const view = phone();
      seenPartOf(view);

      const opened = placed('section', new DOMRect(0, 236, 390, 500));
      opened.className = 'tab';
      document.querySelector('app-sidebar .tab')!.replaceWith(opened);
      TestBed.inject(SidebarTabs).sheet.set('full');
      TestBed.tick();

      expect(watching()).toEqual(new Set([view, document.querySelector('app-sidebar'), opened]));
    });
  });
});
