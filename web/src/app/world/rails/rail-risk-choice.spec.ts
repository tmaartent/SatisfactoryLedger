import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { RailDesignRiskResponse } from '../../api/models/rail-design-risk-response';
import { RailDesignRisksResponse } from '../../api/models/rail-design-risks-response';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { railRiskChoice } from './rail-risk-choice';
import { Train } from './rails';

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
  nearestStation: null,
  ...more,
});
const deadEnd = designRisk({});
const junction = designRisk({
  kind: 'junctionGuardedByBlockSignals',
  site: 'signal',
  sitsAt: 'entry',
  tracks: ['main', 'side'],
  signals: ['entry', 'exit'],
});
const report: RailDesignRisksResponse = {
  risks: [deadEnd, junction],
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
  cars: [],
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
const train = (id: string, risks: TrainRiskResponse[]): Train => ({
  id,
  name: id,
  length: 48,
  twoHeaded: false,
  cars: [],
  stops: [],
  legs: [],
  unpredictableLegs: [],
  risks,
});
const trains = [train('coal', [waitCycle, doesNotFit]), train('ore', [waitCycle, throughLine])];

function chosen(
  given: {
    openTab?: string;
    designRisks?: RailDesignRisksResponse;
    trains?: Train[];
  } = {},
) {
  const openTab = signal<string | undefined>(given.openTab);
  const choice = TestBed.runInInjectionContext(() =>
    railRiskChoice({
      snapshot: () => ({ id: 'snap-1' }),
      designRisks: () => given.designRisks,
      trainReport: () =>
        given.trains && {
          trains: given.trains,
          riskKinds: [],
          notChecked: null,
          allTrains: given.trains,
        },
      openTab,
    }),
  );
  return { choice, openTab };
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
      choice.chosen.set('coal');
      choice.pickedRisk.set(doesNotFit);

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
      choice.pickedRisk.set(waitCycle);

      expect(choice.lit()?.place.signals).toEqual([]);
    });
  });

  describe('which routes are lit', () => {
    const running = [...trains, train('held', [])];

    it("lights the chosen train's route, in its colour, until a risk of it is picked: then those of the risk's trains, the ones held up last", () => {
      const { choice } = chosen({ openTab: 'trains', trains: running });
      expect(choice.litRoutes()).toEqual([]);

      choice.chosen.set('coal');
      expect(choice.litRoutes().map(({ id, colour }) => [id, colour])).toEqual([
        ['coal', '#26c6da'],
      ]);

      choice.chosen.set('ore');
      choice.pickedRisk.set(throughLine);
      expect(choice.litRoutes().map(({ id, colour }) => [id, colour])).toEqual([
        ['ore', '#ffca28'],
        ['held', '#9ccc65'],
      ]);
    });

    it("lights the chosen train's route again while its risk's tab is closed", () => {
      const { choice, openTab } = chosen({ openTab: 'trains', trains: running });
      choice.chosen.set('ore');
      choice.pickedRisk.set(throughLine);

      openTab.set('info');

      expect(choice.litRoutes().map(({ id }) => id)).toEqual(['ore']);
    });

    it('takes the tracks and the numbered stops of a route from its train', () => {
      const [a, b] = [
        { station: 'a', name: 'A' },
        { station: 'b', name: 'B' },
      ];
      const leg = (from: typeof a, to: typeof a, tracks: string[]) => ({
        from,
        to,
        tracks,
        blocks: [],
        lengthMetres: 100,
        problem: null,
        problemText: null,
      });
      const stop = (trainStation: typeof a | null) => ({ name: 'stop', trainStation });
      const shuttle: Train = {
        ...train('shuttle', []),
        stops: [stop(a), stop(b), stop(null), stop(a)],
        legs: [leg(a, b, ['main', 'side']), leg(b, a, ['side', 'loop'])],
      };
      const { choice } = chosen({ trains: [shuttle] });
      choice.chosen.set('shuttle');

      const [route] = choice.litRoutes();

      expect([...route.tracks]).toEqual(['main', 'side', 'loop']);
      expect([...route.stops]).toEqual([
        ['a', [1, 4]],
        ['b', [2]],
      ]);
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
      choice.chosen.set('ore');
      expect(choice.riskIn3d()).toBeNull();

      choice.pickedRisk.set(throughLine);
      expect(choice.riskIn3d()?.query).toEqual(
        expect.objectContaining({
          trainRisk: 'trainStationOnAThroughLine',
          at: 'copper hill',
          train: 'ore',
        }),
      );
    });
  });
});
