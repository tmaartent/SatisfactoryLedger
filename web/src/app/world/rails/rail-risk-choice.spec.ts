import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { TrainResponse } from '../../api/models/train-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { railRiskChoice } from './rail-risk-choice';

const designRisk = (more: Partial<RailDesignRiskResponse>): RailDesignRiskResponse => ({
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
  ...more,
});
const deadEnd = designRisk({});
const lonely = designRisk({ sitsAt: 'lonely', tracks: ['lonely'], unused: true });
const junction = designRisk({
  kind: 'junctionGuardedByBlockSignals',
  site: 'signal',
  sitsAt: 'entry',
  tracks: ['main', 'side'],
  signals: ['entry', 'exit'],
});
const report: RailDesignRisksResponse = {
  risks: [deadEnd, lonely, junction],
  kinds: [],
  notCheckedBecause: null,
};

const trainRisk = (more: Partial<TrainRiskResponse>): TrainRiskResponse => ({
  kind: 'waitCycle',
  site: 'blocks',
  sitsAt: 'block-1',
  trains: ['coal', 'ore'],
  tracks: ['main'],
  position: { x: 60, y: 0, z: 0 },
  numbers: [],
  heldUp: [],
  from: null,
  to: null,
  standing: null,
  ...more,
});
const waitCycle = trainRisk({});
const standing = {
  signal: 'entry',
  room: 32,
  stands: [{ track: 'main', from: 18, to: 50 }],
  tail: [{ track: 'main', from: 2, to: 18 }],
  vehicles: [],
};
const doesNotFit = trainRisk({
  kind: 'doesNotFitAfterPathSignal',
  site: 'signal',
  sitsAt: 'entry',
  trains: ['coal'],
  standing,
});
const throughLine = trainRisk({
  kind: 'trainStationOnAThroughLine',
  site: 'station',
  sitsAt: 'copper hill',
  trains: ['ore'],
  heldUp: ['held'],
});
const train = (id: string, risks: TrainRiskResponse[]): TrainResponse => ({
  id,
  name: id,
  length: 48,
  twoHeaded: false,
  vehicles: [],
  stops: [],
  legs: [],
  unpredictableLegs: [],
  risks,
  riskCount: risks.length,
});
const trains = [
  train('coal', [waitCycle, doesNotFit]),
  train('ore', [waitCycle, throughLine]),
  train('held', []),
];

function chosen(
  given: {
    openTab?: string;
    designRisks?: RailDesignRisksResponse;
    trains?: TrainResponse[];
  } = {},
) {
  const openTab = signal<string | undefined>(given.openTab);
  const designRisks = signal(given.designRisks);
  const listed = signal(given.trains);
  const choice = TestBed.runInInjectionContext(() =>
    railRiskChoice({
      snapshot: () => ({ id: 'snap-1' }),
      designRisks,
      trains: listed,
      openTab,
    }),
  );
  return { choice, openTab, designRisks, listed };
}

describe('the rail risk choice', () => {
  describe('what is lit', () => {
    it('lights the picked rail design risk while the Rail design tab is open', () => {
      const { choice, openTab } = chosen({ openTab: 'rail-design', designRisks: report });
      choice.pickedDesignRisk.set(junction);

      expect(choice.lit()).toEqual({
        tab: 'rail-design',
        risk: junction,
        place: {
          tracks: ['main', 'side'],
          signals: ['entry', 'exit'],
          position: junction.position,
          standing: null,
        },
      });

      openTab.set('info');
      expect(choice.lit()).toBeNull();
    });

    it('lights the picked train risk while the Trains tab is open, its signal and its standing train with it', () => {
      const { choice } = chosen({ openTab: 'trains', trains });
      choice.chosenTrain.set('coal');
      choice.pickedTrainRisk.set(doesNotFit);

      expect(choice.lit()).toEqual({
        tab: 'trains',
        risk: doesNotFit,
        place: {
          tracks: ['main'],
          signals: ['entry'],
          position: doesNotFit.position,
          standing,
        },
      });
    });

    it('lights no signal for a train risk that sits elsewhere', () => {
      const { choice } = chosen({ openTab: 'trains', trains });
      choice.pickedTrainRisk.set(waitCycle);

      expect(choice.lit()?.place.signals).toEqual([]);
    });

    it('lights nothing with no risk picked, or the other tab open', () => {
      const { choice, openTab } = chosen({ openTab: 'trains', designRisks: report, trains });
      expect(choice.lit()).toBeNull();

      choice.pickedDesignRisk.set(junction);
      expect(choice.lit()).toBeNull();

      openTab.set('rail-design');
      choice.pickedTrainRisk.set(waitCycle);
      expect(choice.lit()?.risk).toBe(junction);
    });
  });

  describe('what is chosen', () => {
    it('lets go of the picked train risk when another train is chosen, and keeps it while the same train stays chosen', () => {
      const { choice } = chosen({ trains });
      choice.chosenTrain.set('coal');
      choice.pickedTrainRisk.set(waitCycle);
      expect(choice.pickedTrainRisk()).toBe(waitCycle);

      choice.chosenTrain.set('ore');
      expect(choice.pickedTrainRisk()).toBeNull();
    });

    it('lets go of the picked rail design risk when hiding the unused networks drops it', () => {
      const { choice } = chosen({ designRisks: report });
      choice.showUnusedDesignRisks.set(true);
      choice.pickedDesignRisk.set(lonely);
      expect(choice.pickedDesignRisk()).toBe(lonely);

      choice.showUnusedDesignRisks.set(false);
      expect(choice.pickedDesignRisk()).toBeNull();
    });
  });

  describe('a See in 3D link', () => {
    it('links to the picked rail design risk', () => {
      const { choice } = chosen({ designRisks: report });
      expect(choice.designRiskIn3d()).toBeNull();

      choice.pickedDesignRisk.set(junction);
      expect(choice.designRiskIn3d()?.query).toEqual(
        expect.objectContaining({ railDesign: 'junctionGuardedByBlockSignals', at: 'entry' }),
      );
      expect(choice.designRiskIn3d()?.route).toEqual(['/snapshots', 'snap-1', 'area']);
    });

    it('links to the picked train risk under the chosen train', () => {
      const { choice } = chosen({ trains });
      choice.chosenTrain.set('ore');
      expect(choice.trainRiskIn3d()).toBeNull();

      choice.pickedTrainRisk.set(throughLine);
      expect(choice.trainRiskIn3d()?.query).toEqual(
        expect.objectContaining({
          trainRisk: 'trainStationOnAThroughLine',
          at: 'copper hill',
          train: 'ore',
        }),
      );
    });
  });

  describe('choosing what a link names', () => {
    it('waits for the rail design risks, then picks the one named', () => {
      const { choice, designRisks } = chosen({ openTab: 'rail-design' });
      choice.choose({ tab: 'rail-design', kind: junction.kind, sitsAt: junction.sitsAt });
      TestBed.tick();
      expect(choice.pickedDesignRisk()).toBeNull();

      designRisks.set(report);
      TestBed.tick();
      expect(choice.pickedDesignRisk()).toBe(junction);
    });

    it('shows the unused networks to pick a named risk on one', () => {
      const { choice } = chosen({ openTab: 'rail-design', designRisks: report });
      choice.choose({ tab: 'rail-design', kind: 'deadEnd', sitsAt: 'lonely' });
      TestBed.tick();

      expect(choice.showUnusedDesignRisks()).toBe(true);
      expect(choice.pickedDesignRisk()).toBe(lonely);
    });

    it('picks a named train risk under the train it names', () => {
      const { choice, listed } = chosen({ openTab: 'trains' });
      choice.choose({ tab: 'trains', kind: 'waitCycle', sitsAt: 'block-1', train: 'ore' });
      TestBed.tick();
      expect(choice.chosenTrain()).toBeNull();

      listed.set(trains);
      TestBed.tick();
      expect(choice.chosenTrain()).toBe('ore');
      expect(choice.pickedTrainRisk()).toBe(waitCycle);
    });

    it('picks a named train risk under one of its trains when the train it names is only held up', () => {
      const { choice } = chosen({ openTab: 'trains', trains });
      choice.choose({
        tab: 'trains',
        kind: 'trainStationOnAThroughLine',
        sitsAt: 'copper hill',
        train: 'held',
      });
      TestBed.tick();

      expect(choice.chosenTrain()).toBe('ore');
      expect(choice.pickedTrainRisk()).toBe(throughLine);
    });
  });
});
