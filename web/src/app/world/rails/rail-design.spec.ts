import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { RiskKindResponseOfRailDesignRiskKindAndRailDesignRiskOrder as RailDesignRiskKindResponse } from '../../api/models/risk-kind-response-of-rail-design-risk-kind-and-rail-design-risk-order';
import { RailDesignRiskOrder } from '../../api/models/rail-design-risk-order';
import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { railDesign } from './rail-design';

const deadEnd: RailDesignRiskKindResponse = {
  kind: 'deadEnd',
  title: 'A dead end',
  summary: 'A track end joined to nothing.',
  source: 'Satisfactory Wiki, Buffer Stop',
  sourceUrl: 'https://satisfactory.wiki.gg/wiki/Buffer_Stop',
  order: 'stopsTrains',
  count: 1,
  notCheckedBecause: null,
};
const notJoined: RailDesignRiskKindResponse = {
  ...deadEnd,
  kind: 'trackEndsNotJoined',
  title: 'Track ends not joined',
  count: 1,
  notCheckedBecause: null,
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
  signals: [],
  ...more,
});
const gap = risk({
  kind: 'trackEndsNotJoined',
  tracks: ['west', 'east'],
  numbers: [{ name: 'gap', value: 0.5, unit: 'm' }],
});

function render(
  report: Omit<RailDesignRisksResponse, 'notCheckedBecause'>,
  notCheckedBecause: string | null = null,
) {
  const fixture = TestBed.createComponent(
    DesignRisksTab<RailDesignRiskResponse, RailDesignRiskOrder>,
  );
  fixture.componentRef.setInput('family', railDesign);
  fixture.componentRef.setInput('report', { ...report, notCheckedBecause });
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  return { fixture, element };
}

describe('the Rail design tab (BR-A26)', () => {
  it('lists the kinds in their order under the order they belong to, each with its count, and no chips above them', () => {
    const { element } = render({ risks: [risk({}), gap], kinds: [deadEnd, notJoined] });

    expect(
      [...element.querySelectorAll('h3')].map((heading) => heading.textContent?.trim()),
    ).toEqual(['Stops trains']);
    expect(
      [...element.querySelectorAll('summary')].map(
        (summary) =>
          `${summary.querySelector('strong')?.textContent} ${summary.querySelector('.muted')?.textContent?.trim()}`,
      ),
    ).toEqual(['A dead end · 1', 'Track ends not joined · 1']);
    expect(element.querySelector('.chip')).toBeNull();
  });

  it("links each kind's source on the wiki, opening in a new tab", () => {
    const { element } = render({ risks: [risk({})], kinds: [deadEnd] });

    const link = element.querySelector<HTMLAnchorElement>('.about a');
    expect(link?.textContent?.trim()).toBe('Satisfactory Wiki, Buffer Stop');
    expect(link?.href).toBe('https://satisfactory.wiki.gg/wiki/Buffer_Stop');
    expect(link?.target).toBe('_blank');
    expect(link?.rel).toBe('noopener');
  });

  it('says where each risk sits, in metres, with its numbers', () => {
    const { element } = render({ risks: [gap], kinds: [deadEnd, notJoined] });

    expect(element.querySelector('li button')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Track end at 120, -8 gap: 0.5 m',
    );
  });

  it('says a signal on no known track has no known place', () => {
    const onNoTrack: RailDesignRiskKindResponse = {
      ...deadEnd,
      kind: 'signalOnNoTrack',
      title: 'Signal on no track',
    };
    const { element } = render({
      risks: [risk({ kind: 'signalOnNoTrack', site: 'signal', tracks: [], position: null })],
      kinds: [onNoTrack],
    });

    expect(element.querySelector('li button')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Signal, place not known (on no track the save still holds)',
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
    expect(element.querySelector('li button .concerns')?.textContent).toBe(
      'trains: Coal Express, Iron Run',
    );
  });

  it('names a ring by its site, its counts count first, and a train with no name an unnamed train', () => {
    const ring: RailDesignRiskKindResponse = {
      ...deadEnd,
      kind: 'ringOfBlocks',
      title: 'Ring of blocks',
      order: 'canLockOrCollide',
    };
    const { element } = render({
      risks: [
        risk({
          kind: 'ringOfBlocks',
          site: 'stretch',
          numbers: [
            { name: 'blocks', value: 4, unit: null },
            { name: 'train', value: 1, unit: null },
          ],
          trains: ['', 'Coal Express'],
        }),
      ],
      kinds: [ring],
    });

    expect(element.querySelector('li button strong')?.textContent).toBe('Stretch at 120, -8');
    expect(
      element.querySelector('li button .numbers')?.textContent?.replace(/\s+/g, ' ').trim(),
    ).toBe('4 blocks · 1 train');
    expect(element.querySelector('li button .concerns')?.textContent).toBe(
      'trains: Unnamed train, Coal Express',
    );
  });

  it('picks a risk', () => {
    const { fixture, element } = render({ risks: [risk({})], kinds: [deadEnd, notJoined] });

    element.querySelector<HTMLButtonElement>('li button')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.picked()?.sitsAt).toBe('side');
    expect(element.querySelector('li button')?.getAttribute('aria-pressed')).toBe('true');
  });

  it('offers a See in 3D link under the picked risk when the page gives one', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const { fixture, element } = render({ risks: [risk({}), gap], kinds: [deadEnd, notJoined] });
    expect(element.querySelector('a.see-in-3d')).toBeNull();

    fixture.componentRef.setInput('seeIn3d', {
      route: ['/snapshots', 's1', 'area'],
      query: { x0: '1', y0: '2', x1: '3', y1: '4', railDesign: 'deadEnd', at: 'side' },
    });
    element.querySelector<HTMLButtonElement>('li button')?.click();
    fixture.detectChanges();

    const links = element.querySelectorAll<HTMLAnchorElement>('a.see-in-3d');
    expect(links).toHaveLength(1);
    expect(links[0].closest('li')?.querySelector('button')?.getAttribute('aria-pressed')).toBe(
      'true',
    );
    expect(links[0].textContent?.trim()).toBe('See in 3D');
    expect(links[0].getAttribute('href')).toBe(
      '/snapshots/s1/area?x0=1&y0=2&x1=3&y1=4&railDesign=deadEnd&at=side',
    );
  });

  it('lets go of a risk picked again', () => {
    const { fixture, element } = render({ risks: [risk({})], kinds: [deadEnd, notJoined] });

    element.querySelector<HTMLButtonElement>('li button')?.click();
    fixture.detectChanges();
    element.querySelector<HTMLButtonElement>('li button')?.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.picked()).toBeNull();
    expect(element.querySelector('li button')?.getAttribute('aria-pressed')).toBe('false');
  });

  it('shows every kind not checked, with why, when the snapshot holds no rails', () => {
    const why = "The snapshot doesn't hold the rails: import the save again to check this.";
    const { element } = render(
      { risks: [], kinds: [deadEnd, notJoined].map((kind) => ({ ...kind, count: 0 })) },
      why,
    );

    expect(
      [...element.querySelectorAll('summary .muted')].map((count) => count.textContent?.trim()),
    ).toEqual(['· not checked', '· not checked']);
    expect(element.textContent).toContain(why);
  });

  describe('the risks on unused rail networks', () => {
    const lonely = risk({ sitsAt: 'lonely', tracks: ['lonely'], unused: true });
    const toggle = (element: HTMLElement) =>
      element.querySelector<HTMLInputElement>('.unused input');
    const counts = (element: HTMLElement) =>
      [...element.querySelectorAll('summary')].map(
        (summary) =>
          `${summary.querySelector('strong')?.textContent} ${summary.querySelector('.muted')?.textContent?.trim()}`,
      );

    it('leaves them out until the toggle, off at first, says how many it hides, counts follow it and shows them marked unused', () => {
      const { fixture, element } = render({ risks: [risk({}), lonely], kinds: [deadEnd] });

      expect(toggle(element)?.checked).toBe(false);
      expect(element.querySelector('.unused')?.textContent?.trim()).toBe(
        'Show 1 more on unused rail networks (no train stops on them)',
      );
      expect(counts(element)).toEqual(['A dead end · 1']);
      expect(element.querySelectorAll('li').length).toBe(1);

      toggle(element)!.click();
      fixture.detectChanges();

      expect(counts(element)).toEqual(['A dead end · 2']);
      expect(
        [...element.querySelectorAll('li')].map((li) => li.textContent?.includes('unused')),
      ).toEqual([false, true]);
    });

    it('is not there when it hides nothing', () => {
      const { element } = render({ risks: [risk({})], kinds: [deadEnd] });

      expect(toggle(element)).toBeNull();
    });
  });
});
