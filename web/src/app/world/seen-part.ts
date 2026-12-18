import { afterRenderEffect, DestroyRef, inject, signal, Signal } from '@angular/core';

import { SidebarTabs } from '../sidebar/sidebar-tabs';

export interface ScreenBox {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

interface Sides {
  top: number;
  right: number;
  bottom: number;
  left: number;
}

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
  const followed = ['scroll', 'resize'] as const;
  followed.forEach((event) =>
    window.addEventListener(event, measure, { capture: true, passive: true }),
  );
  afterRenderEffect(() => {
    sidebar.tabs();
    sidebar.current();
    sidebar.collapsed();
    sidebar.sheet();
    resizing.disconnect();
    const element = view();
    if (!element) return;
    [element, ...sidebarParts()].forEach((watched) => resizing.observe(watched));
    measure();
  });
  inject(DestroyRef).onDestroy(() => {
    resizing.disconnect();
    followed.forEach((event) => window.removeEventListener(event, measure, { capture: true }));
  });
  return seen.asReadonly();
}

function sidebarParts(): Element[] {
  const sidebar = document.querySelector('app-sidebar');
  return [sidebar, sidebar?.querySelector('.tab')].filter((part) => part != null);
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
  const covered = sidebarParts().map((part) => coveredBy(shown, part.getBoundingClientRect()));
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
  const leftOver = (cut: Sides) => [width - cut.left - cut.right, height - cut.top - cut.bottom];
  const best = cuts.reduce((a, b) => {
    const [[aw, ah], [bw, bh]] = [leftOver(a), leftOver(b)];
    return bw * bh > aw * ah ? b : a;
  });
  return tooLittleLeft(shown, best) ? none : best;
}

function tooLittleLeft(shown: ScreenBox, cut: Sides): boolean {
  const width = shown.right - shown.left - cut.left - cut.right;
  const height = shown.bottom - shown.top - cut.top - cut.bottom;
  return width < leastPixelsToCentreIn || height < leastPixelsToCentreIn;
}
