import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { railRiskChoice } from './rail-risk-choice';
import { TrainReport } from './train-risk-details';
import { TrainRisksTab } from './train-risks-tab';

const waitCycle: TrainRiskResponse = {
  kind: 'waitCycle',
  site: 'blocks',
  sitsAt: 'block-1',
  trains: ['coal'],
  tracks: ['main'],
  position: { x: 60, y: 0, z: 0 },
  numbers: [],
  heldUp: [],
  from: null,
  to: null,
  standing: null,
};

const coal: TrainResponse = {
  id: 'coal',
  name: 'Coal Run',
  length: 48,
  twoHeaded: false,
  cars: [],
  stops: [],
  legs: [],
  unpredictableLegs: [],
  risks: [waitCycle],
  riskCount: 1,
};

const withCoal: TrainReport = {
  trains: [coal],
  riskKinds: [
    {
      kind: 'waitCycle',
      title: 'Wait cycle',
      summary: 'Trains wait on each other in a ring.',
      source: 'Satisfactory Wiki, Railway signals',
      sourceUrl: 'https://satisfactory.wiki.gg/wiki/Railway_signals',
      order: 'canLock',
      count: 1,
      notCheckedBecause: null,
    },
  ],
  notChecked: null,
  allTrains: [coal],
};

@Component({
  imports: [TrainRisksTab],
  template: `<app-train-risks-tab
    [choice]="choice"
    [report]="report()"
    [failed]="failed()"
    none="No train here."
    [seeIn3d]="seeIn3d()"
  >
    <p class="hint">What the page says first.</p>
  </app-train-risks-tab>`,
})
class Host {
  readonly report = signal<TrainReport | undefined>(withCoal);
  readonly failed = signal<string | null>(null);
  readonly seeIn3d = signal(false);
  readonly choice = railRiskChoice({
    snapshot: () => ({ id: 's1' }),
    designRisks: () => undefined,
    trainReport: this.report,
    openTab: () => undefined,
  });
}

async function render() {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const settle = () => fixture.whenStable();
  const card = () => element.querySelector('section[aria-label="Chosen train risk"]');
  const pick = async () => {
    fixture.componentInstance.choice.chosen.set('coal');
    fixture.componentInstance.choice.pickedRisk.set(waitCycle);
    await settle();
  };
  return { element, host: fixture.componentInstance, settle, card, pick };
}

describe('the Trains tab, alike on the map and in 3D (BR-A27)', () => {
  it("puts the page's own sentence above the trains until a risk is picked, then the picked risk's card", async () => {
    const { element, card, pick } = await render();
    expect(element.querySelector('.hint')).not.toBeNull();

    await pick();

    expect(element.querySelector('.hint')).toBeNull();
    expect(card()?.querySelector('h3')?.textContent).toBe('Wait cycle');
  });

  it('offers See in 3D on the card only where the page asks for it', async () => {
    const { host, settle, card, pick } = await render();
    await pick();
    expect(card()?.querySelector('a')).toBeNull();

    host.seeIn3d.set(true);
    await settle();

    expect(card()?.querySelector('a')?.getAttribute('href')).toContain('trainRisk=waitCycle');
  });

  it("says why the train risks weren't checked, and what the page says when no train is listed", async () => {
    const { element, host, settle } = await render();

    host.report.set({ ...withCoal, notChecked: 'The snapshot is too old.' });
    await settle();
    expect(element.textContent).toContain(
      "The train risks weren't checked: The snapshot is too old.",
    );

    host.report.set({ ...withCoal, trains: [] });
    await settle();
    expect(element.textContent).toContain('No train here.');
    expect(element.querySelector('.hint')).toBeNull();
  });

  it("says while the trains are worked out, and why they couldn't be", async () => {
    const { element, host, settle } = await render();

    host.report.set(undefined);
    await settle();
    expect(element.textContent).toContain(
      "The analysis service is working out the trains' routes and risks.",
    );

    host.failed.set('Server error');
    await settle();
    expect(element.textContent).toContain(
      "The trains' routes and risks couldn't be worked out: Server error",
    );
  });
});
