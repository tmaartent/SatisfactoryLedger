import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { SeeIn3dLink } from '../area/see-in-3d';
import { DesignRisk, Risk } from './design-listing';
import { designRiskChoice, riskChoice, riskOfTheOpenTab } from './risk-choice';
import { RiskPick } from './risk-pick';

const pathRisk = (sitsAt: string, unused = false): DesignRisk => ({
  kind: 'narrowPath',
  sitsAt,
  unused,
  numbers: [],
});
const bend = pathRisk('bend');
const abandoned = pathRisk('abandoned', true);
const paths = { risks: [bend, abandoned] };

const noFuel: Risk = { kind: 'noFuel', sitsAt: 'depot' };
const waiting: Risk = { kind: 'waiting', sitsAt: 'dock' };
const trucks = [
  { id: 'first', risks: [noFuel, waiting] },
  { id: 'second', risks: [waiting] },
  { id: 'quiet', risks: [] },
];

const link = (...route: string[]): SeeIn3dLink => ({ route, query: {} });

function chosen(given: { openTab?: string; paths?: typeof paths; trucks?: typeof trucks } = {}) {
  const openTab = signal(given.openTab);
  const report = signal(given.paths);
  const listed = signal(given.trucks);
  const snapshot = signal<{ id: string } | undefined>({ id: 'snap-1' });
  const choice = TestBed.runInInjectionContext(() =>
    riskChoice({
      snapshot,
      openTab,
      design: {
        tab: 'paths',
        report,
        placeOf: (risk: DesignRisk) => `path ${risk.sitsAt}`,
        linkTo: (risk, snapshot) => link(snapshot, risk.sitsAt),
      },
      underOne: {
        tab: 'trucks',
        listed,
        placeOf: (risk: Risk) => `truck ${risk.sitsAt}`,
        linkTo: (risk, snapshot, truck) => link(snapshot, truck, risk.sitsAt),
      },
    }),
  );
  return { choice, openTab, report, listed, snapshot };
}

describe('the risk choice of any family', () => {
  describe('what is lit', () => {
    it('lights the picked design risk at its place while the design tab is open', () => {
      const { choice, openTab } = chosen({ openTab: 'paths', paths });
      choice.pickedDesignRisk.set(bend);
      expect(choice.lit()).toEqual({ tab: 'paths', risk: bend, place: 'path bend' });

      openTab.set('info');
      expect(choice.lit()).toBeNull();
    });

    it('lights the risk picked under the chosen one while its tab is open', () => {
      const { choice, openTab } = chosen({ openTab: 'trucks', trucks });
      choice.chosen.set('first');
      choice.pickedRisk.set(noFuel);
      expect(choice.lit()).toEqual({ tab: 'trucks', risk: noFuel, place: 'truck depot' });

      openTab.set('info');
      expect(choice.lit()).toBeNull();
    });

    it("lights only the open tab's risk when both tabs hold a picked one", () => {
      const { choice, openTab } = chosen({ openTab: 'trucks', paths, trucks });
      choice.pickedDesignRisk.set(bend);
      expect(choice.lit()).toBeNull();

      choice.pickedRisk.set(waiting);
      expect(choice.lit()?.risk).toBe(waiting);

      openTab.set('paths');
      expect(choice.lit()?.risk).toBe(bend);
    });

    it('draws the design risks of the ticked kinds while the design tab is open, and none behind another tab', () => {
      const { choice, openTab } = chosen({ openTab: 'paths', paths });
      expect(choice.drawn()).toEqual([bend]);
      expect(choice.shownDesignRisks()).toEqual([bend]);

      choice.untickedDesignRisks.set(new Set(['narrowPath']));
      expect(choice.drawn()).toEqual([]);

      choice.untickedDesignRisks.set(new Set());
      openTab.set('trucks');
      expect(choice.drawn()).toEqual([]);
      expect(choice.shownDesignRisks()).toEqual([bend]);
    });
  });

  describe('letting go', () => {
    it('lets go of the picked risk when another one is chosen, and keeps it while the same one stays chosen', () => {
      const { choice } = chosen({ trucks });
      choice.chosen.set('first');
      choice.pickedRisk.set(waiting);
      choice.chosen.set('first');
      expect(choice.pickedRisk()).toBe(waiting);

      choice.chosen.set('second');
      expect(choice.pickedRisk()).toBeNull();
    });

    it('lets go of the picked risk when another snapshot is shown', () => {
      const { choice, snapshot } = chosen({ trucks });
      choice.chosen.set('first');
      choice.pickedRisk.set(waiting);

      snapshot.set({ id: 'snap-2' });
      expect(choice.pickedRisk()).toBeNull();
    });

    it('keeps the picked risk when the chosen one gets more risks, and lets go once it lost that one', () => {
      const { choice, listed } = chosen({ trucks });
      choice.chosen.set('first');
      choice.pickedRisk.set(waiting);

      listed.set([{ id: 'first', risks: [waiting, bend, noFuel] }]);
      expect(choice.pickedRisk()).toBe(waiting);

      listed.set([{ id: 'first', risks: [noFuel] }]);
      expect(choice.pickedRisk()).toBeNull();
    });

    it('lets go of an unused design risk when the unused ones are hidden', () => {
      const { choice } = chosen({ paths });
      choice.showUnusedDesignRisks.set(true);
      choice.pickedDesignRisk.set(abandoned);
      expect(choice.pickedDesignRisk()).toBe(abandoned);

      choice.showUnusedDesignRisks.set(false);
      expect(choice.pickedDesignRisk()).toBeNull();
    });

    it('keeps a design risk that stays listed when the unused ones are hidden', () => {
      const { choice } = chosen({ paths });
      choice.showUnusedDesignRisks.set(true);
      choice.pickedDesignRisk.set(bend);

      choice.showUnusedDesignRisks.set(false);
      expect(choice.pickedDesignRisk()).toBe(bend);
    });

    it('lets go of the picked design risk when another report is shown', () => {
      const { choice, report } = chosen({ paths });
      choice.pickedDesignRisk.set(bend);
      expect(choice.pickedDesignRisk()).toBe(bend);

      report.set({ risks: [bend] });
      expect(choice.pickedDesignRisk()).toBeNull();
    });
  });

  describe('a See in 3D link', () => {
    it('links to the picked design risk in the shown snapshot', () => {
      const { choice, snapshot } = chosen({ paths });
      expect(choice.designRiskIn3d()).toBeNull();

      choice.pickedDesignRisk.set(bend);
      expect(choice.designRiskIn3d()?.route).toEqual(['snap-1', 'bend']);

      snapshot.set(undefined);
      expect(choice.designRiskIn3d()).toBeNull();
    });

    it('links to the picked risk under the chosen one', () => {
      const { choice } = chosen({ trucks });
      choice.chosen.set('second');
      expect(choice.riskIn3d()).toBeNull();

      choice.pickedRisk.set(waiting);
      expect(choice.riskIn3d()?.route).toEqual(['snap-1', 'second', 'dock']);
    });
  });

  describe('choosing what a link names', () => {
    it('waits for the design risks, then picks the one named', () => {
      const { choice, report } = chosen();
      choice.choose({ tab: 'paths', kind: 'narrowPath', sitsAt: 'bend' });
      TestBed.tick();
      expect(choice.pickedDesignRisk()).toBeNull();

      report.set(paths);
      TestBed.tick();
      expect(choice.pickedDesignRisk()).toBe(bend);
    });

    it('shows the unused ones to pick a named risk among them', () => {
      const { choice } = chosen({ paths });
      choice.choose({ tab: 'paths', kind: 'narrowPath', sitsAt: 'abandoned' });
      TestBed.tick();

      expect(choice.showUnusedDesignRisks()).toBe(true);
      expect(choice.pickedDesignRisk()).toBe(abandoned);
    });

    it('waits for the list, then picks the named risk under the one it names', () => {
      const { choice, listed } = chosen();
      choice.choose({ tab: 'trucks', kind: 'waiting', sitsAt: 'dock', chosen: 'second' });
      TestBed.tick();
      expect(choice.chosen()).toBeNull();

      listed.set(trucks);
      TestBed.tick();
      expect(choice.chosen()).toBe('second');
      expect(choice.pickedRisk()).toBe(waiting);
    });

    it("picks the named risk under the first that holds it when the one named doesn't", () => {
      const { choice } = chosen({ trucks });
      choice.choose({ tab: 'trucks', kind: 'waiting', sitsAt: 'dock', chosen: 'quiet' });
      TestBed.tick();

      expect(choice.chosen()).toBe('first');
      expect(choice.pickedRisk()).toBe(waiting);
    });

    it('chooses nothing when no risk is the one named', () => {
      const { choice } = chosen({ trucks });
      choice.choose({ tab: 'trucks', kind: 'waiting', sitsAt: 'gone', chosen: 'first' });
      TestBed.tick();

      expect(choice.chosen()).toBeNull();
      expect(choice.pickedRisk()).toBeNull();
    });
  });
});

describe('the choice of a family without a design tab or See in 3D', () => {
  const noPower: Risk = { kind: 'portWithoutPower', sitsAt: 'hub' };
  const crowded: Risk = { kind: 'crowdedPort', sitsAt: 'hub' };
  const rows = [
    { id: 'drone', risks: [noPower, crowded] },
    { id: 'port without a flight', risks: [noPower] },
  ];

  function chosenRow() {
    const openTab = signal('drones');
    const listed = signal<typeof rows | undefined>(rows);
    const choice = TestBed.runInInjectionContext(() =>
      riskChoice({
        snapshot: signal({ id: 'snap-1' }),
        openTab,
        underOne: { tab: 'drones', listed, placeOf: (risk: Risk) => `port ${risk.sitsAt}` },
      }),
    );
    return { choice, openTab, listed };
  }

  it('lights the risk picked under the chosen row while its tab is open', () => {
    const { choice, openTab } = chosenRow();
    choice.chosen.set('port without a flight');
    choice.pickedRisk.set(noPower);
    expect(choice.lit()).toEqual({ tab: 'drones', risk: noPower, place: 'port hub' });

    openTab.set('info');
    expect(choice.lit()).toBeNull();
  });

  it('lets go of the picked risk and keeps the row chosen', () => {
    const { choice } = chosenRow();
    choice.chosen.set('drone');
    choice.pickedRisk.set(crowded);

    choice.pickedRisk.set(null);
    expect(choice.lit()).toBeNull();
    expect(choice.chosen()).toBe('drone');
  });

  it('lets go of the picked risk with the row it was picked under', () => {
    const { choice } = chosenRow();
    choice.chosen.set('drone');
    choice.pickedRisk.set(crowded);

    choice.chosen.set(null);
    expect(choice.pickedRisk()).toBeNull();
    expect(choice.lit()).toBeNull();
  });

  it('waits for the list, then picks the named risk under the row it names', () => {
    const { choice, listed } = chosenRow();
    listed.set(undefined);
    choice.choose({
      tab: 'drones',
      kind: noPower.kind,
      sitsAt: noPower.sitsAt,
      chosen: 'port without a flight',
    });
    TestBed.tick();
    expect(choice.chosen()).toBeNull();

    listed.set(rows);
    TestBed.tick();
    expect(choice.chosen()).toBe('port without a flight');
    expect(choice.pickedRisk()).toBe(noPower);
  });
});

describe('the choice of a design risk by itself', () => {
  const steep: DesignRisk = { ...pathRisk('hill'), kind: 'steepPath' };
  const roads = { risks: [bend, abandoned, steep] };
  const alone = (report: () => typeof roads | undefined = () => roads) =>
    TestBed.runInInjectionContext(() =>
      designRiskChoice({
        snapshot: () => ({ id: 'snap-1' }),
        report,
        linkTo: (risk, snapshot) => link(snapshot, risk.sitsAt),
      }),
    );

  it('shows the listed risks of the ticked kinds', () => {
    const choice = alone();
    expect(choice.shown()).toEqual([bend, steep]);

    choice.unticked.set(new Set(['narrowPath']));
    expect(choice.shown()).toEqual([steep]);

    choice.unticked.set(new Set());
    choice.showUnused.set(true);
    expect(choice.shown()).toEqual([bend, abandoned, steep]);
  });

  it('lets go of the picked risk when its kind is unticked, and keeps it when another kind is', () => {
    const choice = alone();
    choice.picked.set(bend);

    choice.unticked.set(new Set(['steepPath']));
    expect(choice.picked()).toBe(bend);

    choice.unticked.set(new Set(['steepPath', 'narrowPath']));
    expect(choice.picked()).toBeNull();
  });

  it('links to the picked risk in the shown snapshot', () => {
    const choice = alone();
    expect(choice.in3d()).toBeNull();

    choice.picked.set(steep);
    expect(choice.in3d()?.route).toEqual(['snap-1', 'hill']);
  });

  it('tells two risks of one kind at the same place apart in its link', () => {
    const otherEnd = { ...bend };
    const link = vi.fn();
    const choice = TestBed.runInInjectionContext(() =>
      designRiskChoice({
        snapshot: () => ({ id: 'snap-1' }),
        report: () => ({ risks: [bend, steep, otherEnd] }),
        linkTo: link,
      }),
    );
    choice.picked.set(otherEnd);
    choice.in3d();
    const named = link.mock.calls[0][0];

    choice.picked.set(null);
    choice.choose(named);
    TestBed.tick();

    expect(choice.picked()).toBe(otherEnd);
  });

  it('ticks its kind again to pick the risk a link names', () => {
    const choice = alone();
    choice.unticked.set(new Set(['steepPath', 'narrowPath']));

    choice.choose({ kind: 'steepPath', sitsAt: 'hill' });
    TestBed.tick();

    expect(choice.unticked()).toEqual(new Set(['narrowPath']));
    expect(choice.picked()).toBe(steep);
  });
});

describe('the risk of the open tab, for families chosen apart', () => {
  const families = (openTab: () => string | undefined) => {
    const pickedPath = signal<DesignRisk | null>(null);
    const pickedTruckRisk = signal<Risk | null>(null);
    const pathRequests: RiskPick[] = [];
    const truckRequests: RiskPick[] = [];
    const ofTheOpenTab = riskOfTheOpenTab({
      openTab,
      design: {
        tab: 'paths',
        picked: pickedPath,
        shown: () => [],
        placeOf: (risk: DesignRisk) => `path ${risk.sitsAt}`,
        choose: (risk) => pathRequests.push(risk),
      },
      underOne: {
        tab: 'trucks',
        picked: pickedTruckRisk,
        placeOf: (risk: Risk) => `truck ${risk.sitsAt}`,
        choose: (risk) => truckRequests.push(risk),
      },
    });
    return { ofTheOpenTab, pickedPath, pickedTruckRisk, pathRequests, truckRequests };
  };

  it("lights the open tab's pick at its place, and nothing while another tab is open", () => {
    const openTab = signal<string | undefined>('paths');
    const { ofTheOpenTab, pickedPath, pickedTruckRisk } = families(openTab);
    pickedPath.set(bend);
    pickedTruckRisk.set(waiting);
    expect(ofTheOpenTab.lit()).toEqual({ tab: 'paths', risk: bend, place: 'path bend' });

    openTab.set('trucks');
    expect(ofTheOpenTab.lit()).toEqual({ tab: 'trucks', risk: waiting, place: 'truck dock' });

    openTab.set('info');
    expect(ofTheOpenTab.lit()).toBeNull();
  });

  it('hands a link to the family of the tab it names', () => {
    const { ofTheOpenTab, pathRequests, truckRequests } = families(() => undefined);

    ofTheOpenTab.choose({ tab: 'trucks', kind: 'waiting', sitsAt: 'dock', chosen: 'second' });
    ofTheOpenTab.choose({ tab: 'paths', kind: 'narrowPath', sitsAt: 'bend' });

    expect(truckRequests).toEqual([
      { tab: 'trucks', kind: 'waiting', sitsAt: 'dock', chosen: 'second' },
    ]);
    expect(pathRequests).toEqual([{ tab: 'paths', kind: 'narrowPath', sitsAt: 'bend' }]);
  });

  it('lights the pick of a family with design risks only', () => {
    const openTab = signal<string | undefined>('pipes');
    const picked = signal<DesignRisk | null>(bend);
    const ofTheOpenTab = riskOfTheOpenTab({
      openTab,
      design: {
        tab: 'pipes',
        picked,
        shown: () => [],
        placeOf: (risk: DesignRisk) => risk.sitsAt,
        choose: () => 0,
      },
    });
    expect(ofTheOpenTab.lit()).toEqual({ tab: 'pipes', risk: bend, place: 'bend' });

    openTab.set('info');
    expect(ofTheOpenTab.lit()).toBeNull();
  });

  it('draws the design risks it shows while their tab is open, and none behind another tab', () => {
    const openTab = signal<string | undefined>('pipes');
    const shown = signal<DesignRisk[]>([bend]);
    const ofTheOpenTab = riskOfTheOpenTab({
      openTab,
      design: {
        tab: 'pipes',
        picked: signal(null),
        shown,
        placeOf: (risk: DesignRisk) => risk.sitsAt,
        choose: () => 0,
      },
    });
    expect(ofTheOpenTab.drawn()).toEqual([bend]);

    openTab.set('info');
    expect(ofTheOpenTab.drawn()).toEqual([]);
  });
});
