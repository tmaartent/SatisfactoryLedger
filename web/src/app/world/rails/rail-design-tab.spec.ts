import { TestBed } from '@angular/core/testing';

import { RailDesignRiskKindResponse } from '../../api/models/rail-design-risk-kind-response';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { RailDesignTab } from './rail-design-tab';

const deadEnd: RailDesignRiskKindResponse = {
  kind: 'deadEnd',
  title: 'A dead end',
  summary: 'A track end joined to nothing.',
  source: 'Satisfactory Wiki, Railway: Buffer stop',
  order: 'stopsTrains',
  count: 1,
  checked: true,
  notCheckedBecause: null,
};
const notJoined: RailDesignRiskKindResponse = {
  ...deadEnd,
  kind: 'trackEndsNotJoined',
  title: 'Track ends not joined',
  count: 1,
};
const risk = (more: Partial<RailDesignRiskResponse>): RailDesignRiskResponse => ({
  kind: 'deadEnd',
  site: 'trackEnd',
  sitsAt: 'side',
  tracks: ['side'],
  signalsInError: [],
  position: { x: 120.4, y: -8, z: 0 },
  numbers: [],
  unused: false,
  trains: [],
  ...more,
});
const gap = risk({
  kind: 'trackEndsNotJoined',
  tracks: ['west', 'east'],
  numbers: [{ name: 'gap', value: 0.5, unit: 'm' }],
});

function render(report: RailDesignRisksResponse) {
  const fixture = TestBed.createComponent(RailDesignTab);
  fixture.componentRef.setInput('report', report);
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  return { fixture, element };
}

describe('the Rail design tab (BR-A26)', () => {
  it('lists the kinds in their order under the order they belong to, each with a chip and its count', () => {
    const { element } = render({ risks: [risk({}), gap], kinds: [deadEnd, notJoined] });

    expect(
      [...element.querySelectorAll('h3')].map((heading) => heading.textContent?.trim()),
    ).toEqual(['Stops trains']);
    expect(
      [...element.querySelectorAll('.chip')].map((chip) =>
        chip.textContent?.replace(/\s+/g, ' ').trim(),
      ),
    ).toEqual(['A dead end 1', 'Track ends not joined 1']);
    expect(element.querySelectorAll('summary strong')[1].textContent).toBe('Track ends not joined');
  });

  it('says where each risk sits, in metres, with its numbers', () => {
    const { element } = render({ risks: [gap], kinds: [deadEnd, notJoined] });

    expect(element.querySelector('li button')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Track end at 120, -8 gap: 0.5 m',
    );
  });

  it('says which trains a dead-end station holds', () => {
    const deadEndStation: RailDesignRiskKindResponse = {
      ...deadEnd,
      kind: 'deadEndStation',
      title: 'Dead-end station',
      order: 'canLockOrCollide',
    };
    const { element } = render({
      risks: [
        risk({
          kind: 'deadEndStation',
          site: 'station',
          sitsAt: 'copper hill',
          trains: ['Coal Express', 'Iron Run'],
        }),
      ],
      kinds: [deadEndStation],
    });

    expect(element.querySelector('li button strong')?.textContent).toBe('Train station at 120, -8');
    expect(element.querySelector('li button .trains')?.textContent).toBe(
      'trains: Coal Express, Iron Run',
    );
  });

  it('picks a risk', () => {
    const { fixture, element } = render({ risks: [risk({})], kinds: [deadEnd, notJoined] });

    element.querySelector<HTMLButtonElement>('li button')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.picked()?.sitsAt).toBe('side');
    expect(element.querySelector('li button')?.getAttribute('aria-pressed')).toBe('true');
  });

  it('shows every kind not checked, with why, when the snapshot holds no rails', () => {
    const why = "The snapshot doesn't hold the rails: import the save again to check this.";
    const { element } = render({
      risks: [],
      kinds: [deadEnd, notJoined].map((kind) => ({
        ...kind,
        count: 0,
        checked: false,
        notCheckedBecause: why,
      })),
    });

    expect(
      [...element.querySelectorAll('summary .muted')].map((count) => count.textContent?.trim()),
    ).toEqual(['· not checked', '· not checked']);
    expect(element.textContent).toContain(why);
  });
});
