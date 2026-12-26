import { TestBed } from '@angular/core/testing';

import { VehiclePathDesignRiskOrder } from '../../api/models/vehicle-path-design-risk-order';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { pathDesign } from './path-design';

const deadEnds: VehiclePathDesignRisksResponse['kinds'][number] = {
  kind: 'deadEnd',
  title: 'Dead end',
  summary: 'Paths only arrive here or only leave.',
  source: 'Truck Test World, B5',
  sourceUrl: 'https://github.com/tmaartent/SatisfactoryLedger/issues/383',
  order: 'stopsVehicles',
  count: 1,
  notCheckedBecause: null,
};
const kinds: VehiclePathDesignRisksResponse['kinds'] = [
  { ...deadEnds, kind: 'stationOffThePaths', title: 'Station off the paths' },
  deadEnds,
];

const roadEnd: VehiclePathDesignRiskResponse = {
  kind: 'deadEnd',
  sitsAt: 'the end',
  paths: ['there'],
  position: { x: 1250.4, y: -8, z: 0 },
  numbers: [],
  unused: false,
  station: null,
  way: 'onlyArrive',
  nearestStation: null,
};
const loneStation: VehiclePathDesignRiskResponse = {
  ...roadEnd,
  kind: 'stationOffThePaths',
  sitsAt: 'lone',
  paths: [],
  numbers: [{ name: 'nearest path node', value: 22.44, unit: 'm' }],
  station: 'Coal in',
  way: null,
};
const halfBuilt: VehiclePathDesignRiskResponse = {
  ...roadEnd,
  sitsAt: 'half-built end',
  unused: true,
  way: 'onlyLeave',
};

function render(
  risks: VehiclePathDesignRiskResponse[],
  notCheckedBecause: string | null = null,
  shownKinds = kinds,
) {
  const fixture = TestBed.createComponent(
    DesignRisksTab<VehiclePathDesignRiskResponse, VehiclePathDesignRiskOrder>,
  );
  fixture.componentRef.setInput('family', pathDesign);
  fixture.componentRef.setInput('report', { risks, kinds: shownKinds, notCheckedBecause });
  fixture.componentRef.setInput('unticked', new Set());
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  const texts = (selector: string) =>
    [...element.querySelectorAll(selector)].map((one) =>
      one.textContent?.replace(/\s+/g, ' ').trim(),
    );
  return { fixture, element, texts };
}

describe('the Path design tab (BR-A29)', () => {
  it('lists the kinds in their order with a count each, and each risk with its place and numbers', () => {
    const { texts } = render([loneStation, roadEnd]);

    expect(texts('h3')).toEqual(['Stops vehicles']);
    expect(texts('summary')).toEqual(['Station off the paths· 1', 'Dead end· 1']);
    expect(texts('li')).toEqual([
      'Coal in at 1,250, -8 nearest path node: 22.4 m',
      'Path node at 1,250, -8: paths only arrive',
    ]);
  });

  it('names a truck station never renamed after its kind, and says when a place is not known', () => {
    const { texts } = render([
      { ...loneStation, station: '', numbers: [] },
      { ...roadEnd, position: null },
    ]);

    expect(texts('li')).toEqual([
      'Truck station at 1,250, -8',
      'Path node, place not known (on no path with a shape in the save): paths only arrive',
    ]);
  });

  it('offers a tick box on each kind that has risks, ticked at first, and passes on what is unticked', () => {
    const { fixture, element } = render([roadEnd]);
    const boxes = element.querySelectorAll<HTMLInputElement>('summary input');
    expect([...boxes].map((box) => box.getAttribute('aria-label'))).toEqual(['Show Dead end']);
    expect(boxes[0].checked).toBe(true);

    boxes[0].click();
    fixture.detectChanges();
    expect(fixture.componentInstance.unticked()).toEqual(new Set(['deadEnd']));
    expect(boxes[0].checked).toBe(false);

    boxes[0].click();
    fixture.detectChanges();
    expect(fixture.componentInstance.unticked()).toEqual(new Set());
  });

  it('ticks a hidden kind again when one of its risks is chosen, so the map shows what it lights', () => {
    const { fixture, element } = render([loneStation, roadEnd]);
    fixture.componentInstance.unticked.set(new Set(['deadEnd', 'stationOffThePaths']));
    fixture.detectChanges();

    element.querySelectorAll<HTMLButtonElement>('li button')[1].click();
    fixture.detectChanges();

    expect(fixture.componentInstance.picked()).toBe(roadEnd);
    expect(fixture.componentInstance.unticked()).toEqual(new Set(['stationOffThePaths']));
  });

  it('lists the risks of unused networks only when asked for', () => {
    const { fixture, element, texts } = render([loneStation, halfBuilt]);
    expect(texts('label.unused')).toEqual(['Unused vehicle path networks too (1 more)']);
    expect(texts('summary')).toEqual(['Station off the paths· 1', 'Dead end· 0']);

    element.querySelector<HTMLInputElement>('label.unused input')?.click();
    fixture.detectChanges();
    expect(texts('summary')).toEqual(['Station off the paths· 1', 'Dead end· 1']);
    expect(texts('li').at(-1)).toBe('Path node at 1,250, -8: paths only leave · unused');
  });

  it('says every kind was not checked, with the reason, and not that there are no risks', () => {
    const why = "The snapshot doesn't hold the vehicle paths: import the save again to check this.";
    const { element, texts } = render([], why);

    expect(texts('summary')).toEqual([
      'Station off the paths· not checked',
      'Dead end· not checked',
    ]);
    expect(element.textContent).toContain(why);
    expect(element.textContent).not.toContain('No vehicle path design risks stand here.');
  });
});
