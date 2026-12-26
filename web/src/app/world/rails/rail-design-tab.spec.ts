import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { railRiskChoice } from './rail-risk-choice';
import { RailDesignTab } from './rail-design-tab';

const deadEnd: RailDesignRiskResponse = {
  kind: 'deadEnd',
  site: 'trackEnd',
  sitsAt: 'side',
  tracks: ['side'],
  signalsInError: [],
  position: { x: 120, y: -8, z: 0 },
  numbers: [],
  unused: false,
  trains: [],
  signals: [],
  nearestStation: null,
};

const checked: RailDesignRisksResponse = {
  risks: [deadEnd],
  kinds: [
    {
      kind: 'deadEnd',
      title: 'A dead end',
      summary: 'A track end joined to nothing.',
      source: 'Satisfactory Wiki, Buffer Stop',
      sourceUrl: 'https://satisfactory.wiki.gg/wiki/Buffer_Stop',
      order: 'stopsTrains',
      count: 1,
      notCheckedBecause: null,
    },
  ],
  notCheckedBecause: null,
};

@Component({
  imports: [RailDesignTab],
  template: `<app-rail-design-tab
    [choice]="choice"
    [report]="report()"
    [failed]="null"
    [seeIn3d]="seeIn3d()"
  >
    <p class="hint">What the page says first.</p>
  </app-rail-design-tab>`,
})
class Host {
  readonly report = signal<RailDesignRisksResponse | undefined>(checked);
  readonly seeIn3d = signal(false);
  readonly choice = railRiskChoice({
    snapshot: () => ({ id: 's1' }),
    designRisks: this.report,
    trainReport: () => undefined,
    openTab: () => undefined,
  });
}

async function render() {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const settle = () => fixture.whenStable();
  const card = () => element.querySelector('section[aria-label="Chosen rail design risk"]');
  return { fixture, element, host: fixture.componentInstance, settle, card };
}

describe('the Rail design tab, alike on the map and in 3D (BR-A26)', () => {
  it("puts the page's own sentence above the risks until one is picked, then the picked risk's card", async () => {
    const { element, host, settle, card } = await render();
    expect(element.querySelector('.hint')).not.toBeNull();
    expect(card()).toBeNull();

    host.choice.pickedDesignRisk.set(deadEnd);
    await settle();

    expect(element.querySelector('.hint')).toBeNull();
    expect(card()?.querySelector('h3')?.textContent).toBe('A dead end');
  });

  it('offers See in 3D on the card only where the page asks for it', async () => {
    const { host, settle, card } = await render();
    host.choice.pickedDesignRisk.set(deadEnd);
    await settle();
    expect(card()?.querySelector('a')).toBeNull();

    host.seeIn3d.set(true);
    await settle();

    expect(card()?.querySelector('a')?.textContent?.trim()).toBe('See in 3D');
    expect(card()?.querySelector('a')?.getAttribute('href')).toContain('railDesign=deadEnd');
  });

  it('lets go of the picked risk on Clear', async () => {
    const { host, settle, card } = await render();
    host.choice.pickedDesignRisk.set(deadEnd);
    await settle();

    card()?.querySelector<HTMLButtonElement>('button')?.click();
    await settle();

    expect(host.choice.pickedDesignRisk()).toBeNull();
    expect(card()).toBeNull();
  });

  it("says why the rail design risks weren't checked in place of the page's sentence", async () => {
    const { element, host, settle } = await render();

    host.report.set({ ...checked, risks: [], notCheckedBecause: 'The snapshot holds no rails.' });
    await settle();

    expect(element.textContent).toContain(
      "The rail design risks weren't checked: The snapshot holds no rails.",
    );
    expect(element.querySelector('.hint')).toBeNull();
  });
});
