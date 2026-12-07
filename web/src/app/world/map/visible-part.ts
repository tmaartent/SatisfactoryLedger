export interface ScreenBox {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

export interface Sides {
  top: number;
  right: number;
  bottom: number;
  left: number;
}

const leastPixelsToCentreIn = 120;

export function coveredSides(map: ScreenBox, tab: ScreenBox | null): Sides {
  const none = { top: 0, right: 0, bottom: 0, left: 0 };
  if (
    !tab ||
    tab.left >= map.right ||
    tab.right <= map.left ||
    tab.top >= map.bottom ||
    tab.bottom <= map.top
  )
    return none;
  const [width, height] = [map.right - map.left, map.bottom - map.top];
  const cuts: Sides[] = [
    { ...none, top: tab.bottom - map.top },
    { ...none, right: map.right - tab.left },
    { ...none, bottom: map.bottom - tab.top },
    { ...none, left: tab.right - map.left },
  ];
  const left = (cut: Sides) => [width - cut.left - cut.right, height - cut.top - cut.bottom];
  const best = cuts.reduce((a, b) => {
    const [[aw, ah], [bw, bh]] = [left(a), left(b)];
    return bw * bh > aw * ah ? b : a;
  });
  return tooLittleLeft(map, best) ? none : best;
}

function tooLittleLeft(map: ScreenBox, cut: Sides): boolean {
  const width = map.right - map.left - cut.left - cut.right;
  const height = map.bottom - map.top - cut.top - cut.bottom;
  return width < leastPixelsToCentreIn || height < leastPixelsToCentreIn;
}

export function coveredBySidebar(page: ScreenBox): Sides {
  const sidebar = document.querySelector('app-sidebar');
  const covered = [sidebar, sidebar?.querySelector('.tab')]
    .filter((element) => element != null)
    .map((element) => coveredSides(page, element.getBoundingClientRect()));
  const most = (side: keyof Sides) => Math.max(0, ...covered.map((sides) => sides[side]));
  const cut = {
    top: most('top'),
    right: most('right'),
    bottom: most('bottom'),
    left: most('left'),
  };
  return tooLittleLeft(page, cut) ? { top: 0, right: 0, bottom: 0, left: 0 } : cut;
}
