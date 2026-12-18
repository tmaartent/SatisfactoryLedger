import { afterRenderEffect, DestroyRef, inject, signal, Signal } from '@angular/core';

import { SidebarTabs } from '../sidebar/sidebar-tabs';

export interface ScreenBox {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

type Sides = ScreenBox;

const none: Sides = { top: 0, right: 0, bottom: 0, left: 0 };
const leastPixelsToCentreIn = 120;

export function seenPart(view: () => HTMLElement | undefined): Signal<ScreenBox> {
  const sidebar = inject(SidebarTabs);
  const seen = signal<ScreenBox>(none, { equal: sameBox });
  const measure = () => {
    const element = view();
    if (element) seen.set(seenOf(element));
  };
  const resizing = new ResizeObserver(measure);
  afterRenderEffect(() => {
    sidebar.tabs();
    sidebar.current();
    sidebar.collapsed();
    sidebar.sheet();
    resizing.disconnect();
    const element = view();
    if (!element) return;
    const bar = document.querySelector('app-sidebar');
    [element, bar, bar?.querySelector('.tab')]
      .filter((watched) => watched != null)
      .forEach((watched) => resizing.observe(watched));
    measure();
  });
  inject(DestroyRef).onDestroy(() => resizing.disconnect());
  return seen.asReadonly();
}

function sameBox(a: ScreenBox, b: ScreenBox): boolean {
  return a.left === b.left && a.top === b.top && a.right === b.right && a.bottom === b.bottom;
}

function seenOf(view: HTMLElement): ScreenBox {
  const rect = view.getBoundingClientRect();
  const toolbar = document.querySelector('.toolbar')?.getBoundingClientRect().bottom ?? 0;
  const shown = {
    left: rect.left,
    right: rect.right,
    top: Math.max(rect.top, toolbar),
    bottom: Math.min(rect.bottom, window.innerHeight),
  };
  const covered = coveredBySidebar(shown);
  return {
    top: shown.top + covered.top - rect.top,
    bottom: shown.bottom - covered.bottom - rect.top,
    left: shown.left + covered.left - rect.left,
    right: shown.right - covered.right - rect.left,
  };
}

function coveredBySidebar(shown: ScreenBox): Sides {
  const sidebar = document.querySelector('app-sidebar');
  const covered = [sidebar, sidebar?.querySelector('.tab')]
    .filter((element) => element != null)
    .map((element) => coveredBy(shown, element.getBoundingClientRect()));
  const most = (side: keyof Sides) => Math.max(0, ...covered.map((sides) => sides[side]));
  const cut = {
    top: most('top'),
    right: most('right'),
    bottom: most('bottom'),
    left: most('left'),
  };
  return tooLittleLeft(shown, cut) ? none : cut;
}

function coveredBy(shown: ScreenBox, cover: ScreenBox): Sides {
  if (
    cover.left >= shown.right ||
    cover.right <= shown.left ||
    cover.top >= shown.bottom ||
    cover.bottom <= shown.top
  )
    return none;
  const [width, height] = [shown.right - shown.left, shown.bottom - shown.top];
  const cuts: Sides[] = [
    { ...none, top: cover.bottom - shown.top },
    { ...none, right: shown.right - cover.left },
    { ...none, bottom: shown.bottom - cover.top },
    { ...none, left: cover.right - shown.left },
  ];
  const left = (cut: Sides) => [width - cut.left - cut.right, height - cut.top - cut.bottom];
  const best = cuts.reduce((a, b) => {
    const [[aw, ah], [bw, bh]] = [left(a), left(b)];
    return bw * bh > aw * ah ? b : a;
  });
  return tooLittleLeft(shown, best) ? none : best;
}

function tooLittleLeft(shown: ScreenBox, cut: Sides): boolean {
  const width = shown.right - shown.left - cut.left - cut.right;
  const height = shown.bottom - shown.top - cut.top - cut.bottom;
  return width < leastPixelsToCentreIn || height < leastPixelsToCentreIn;
}
