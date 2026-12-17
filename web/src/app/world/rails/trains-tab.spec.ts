import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { TrackResponse } from '../../api/models/track-response';
import { TrainResponse } from '../../api/models/train-response';
import { RailRiskKindResponseOfTrainRiskKindAndTrainRiskOrder as TrainRiskKindResponse } from '../../api/models/rail-risk-kind-response-of-train-risk-kind-and-train-risk-order';
import { TrainRiskResponse } from '../../api/models/train-risk-response';
import { UnpredictableLegResponse } from '../../api/models/unpredictable-leg-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { SeeIn3dLink } from '../area/see-in-3d';
import { trainColours } from './train-colours';
import { TrainsTab } from './trains-tab';

const locomotive = (id: string, facesBackwards = false): VehicleResponse => ({
  id,
  kind: 'locomotive',
  facesBackwards,
});
const wagon = (id: string): VehicleResponse => ({
  id,
  kind: 'freightWagon',
  facesBackwards: false,
});

const train = (
  id: string,
  name: string,
  vehicles: VehicleResponse[],
  stops: (string | null)[],
  twoHeaded = false,
  unpredictableLegs: UnpredictableLegResponse[] = [],
): TrainResponse => ({
  id,
  name,
  length: vehicles.length * 16,
  twoHeaded,
  vehicles,
  stops: stops.map((stop) => ({
    trainStation: stop === null ? null : { station: stop.toLowerCase(), name: stop },
  })),
  legs: [],
  unpredictableLegs,
  risks: [],
  riskCount: 0,
});

const stop = (name: string) => ({ station: name.toLowerCase(), name });

const tracks: TrackResponse[] = Array.from({ length: 14 }, (_, i) => ({
  id: `t${i}`,
  block: i,
  blockColour: i % 2,
  pathBlock: i === 1,
  lengthMetres: i === 0 ? 30 : 10,
  railNetwork: 0,
  curve: [],
}));

const coalExpressSansRoute = train(
  'coal',
  'Coal Express',
  [locomotive('l1'), wagon('w1'), wagon('w2'), locomotive('l2', true)],
  ['Coal Mine', 'Copper Hill', 'Steel Works'],
  true,
  [
    { from: stop('Copper Hill'), to: stop('Steel Works'), why: 'equalRoutes' },
    { from: stop('Steel Works'), to: stop('Coal Mine'), why: 'noWay' },
    { from: stop('Coal Mine'), to: null, why: 'noTrainStation' },
  ],
);
const coalExpress: TrainResponse = {
  ...coalExpressSansRoute,
  legs: [
    {
      from: stop('Coal Mine'),
      to: stop('Copper Hill'),
      tracks: tracks.map((track) => track.id),
      blocks: tracks.map((track) => track.block),
    },
  ],
};
const shunter = train('shunter', 'Shunter', [locomotive('l3')], []);
const shuttle = train('shuttle', 'Shuttle', [locomotive('l4', true), wagon('w3')], ['Coal Mine']);
const ghostRun = train('ghost', 'Ghost Run', [locomotive('l5')], ['Coal Mine', null], false, [
  { from: stop('Coal Mine'), to: null, why: 'noTrainStation' },
  { from: null, to: stop('Coal Mine'), why: 'noTrainStation' },
]);

const nameless = train('nameless', '', [locomotive('l6')], []);

const kindTitles = [
  ['noPath', 'No path', 'trainErrors'],
  ['stationUnreachableWithSignals', 'Station unreachable with signals', 'trainErrors'],
  ['invalidLocomotivePlacement', 'Invalid locomotive placement', 'trainErrors'],
  ['waitCycle', 'Wait cycle', 'canLock'],
  ['longerThanItsPlatforms', 'Longer than its platforms', 'worksBadly'],
  ['trainStationOnAThroughLine', 'Train station on a through line', 'minor'],
] as const;
const riskKinds = (): TrainRiskKindResponse[] =>
  kindTitles.map(([kind, title, order]) => ({
    kind,
    title,
    summary: `${title}, in a line.`,
    source: "The game's train error",
    sourceUrl: 'https://satisfactory.wiki.gg/wiki/Electric_Locomotive#Automation',
    order,
    count: 0,
  }));
const riskAt = (
  kind: TrainRiskResponse['kind'],
  from: string,
  to: string,
  track: string,
): TrainRiskResponse => ({
  kind,
  trains: ['ore'],
  from: stop(from),
  to: stop(to),
  site: 'station',
  sitsAt: to.toLowerCase(),
  tracks: [track],
  position: { x: 1200.4, y: -350, z: 0 },
  numbers: [],
  heldUp: [],
  standing: null,
});
const oreRun: TrainResponse = {
  ...coalExpress,
  id: 'ore',
  name: 'Ore Run',
  risks: [
    riskAt('noPath', 'Steel Works', 'Coal Mine', 't9'),
    riskAt('stationUnreachableWithSignals', 'Coal Mine', 'Copper Hill', 't5'),
  ],
  riskCount: 2,
};

@Component({
  imports: [TrainsTab],
  template: `<app-trains-tab
    [trains]="trains()"
    [riskKinds]="riskKinds()"
    [notChecked]="notChecked()"
    [allTrains]="allTrains()"
    [(chosen)]="chosen"
    [(picked)]="picked"
    [seeIn3d]="seeIn3d()"
  />`,
})
class Host {
  readonly trains = signal([coalExpress, shunter, shuttle, ghostRun, nameless, oreRun]);
  readonly riskKinds = signal(riskKinds());
  readonly notChecked = signal<string | null>(null);
  readonly allTrains = signal<TrainResponse[] | null>(null);
  readonly chosen = signal<string | null>(null);
  readonly picked = signal<TrainRiskResponse | null>(null);
  readonly seeIn3d = signal<SeeIn3dLink | null>(null);
}

async function render() {
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const pills = () => [...element.querySelectorAll<HTMLButtonElement>('.picker > li > button')];
  const pick = async (name: string) => {
    pills()
      .find((pill) => pill.querySelector('.name')?.textContent?.trim() === name)!
      .click();
    await fixture.whenStable();
  };
  const text = (selector: string) =>
    element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  return { fixture, host: fixture.componentInstance, element, pills, pick, text };
}

describe('TrainsTab: every train, and the chosen one to scale with its timetable', () => {
  it('lists every train as a row with a dot in its own colour, none chosen at first', async () => {
    const { pills, element } = await render();

    expect(pills().map((pill) => pill.querySelector('.name')?.textContent?.trim())).toEqual([
      'Coal Express',
      'Shunter',
      'Shuttle',
      'Ghost Run',
      'Unnamed train',
      'Ore Run',
    ]);
    expect(pills().map((pill) => pill.style.getPropertyValue('--train'))).toEqual([
      '#26c6da',
      '#ffca28',
      '#9ccc65',
      '#f06292',
      '#9575cd',
      '#ff8a65',
    ]);
    expect(pills().every((pill) => pill.querySelector('.swatch'))).toBe(true);
    expect(pills().every((pill) => pill.getAttribute('aria-expanded') === 'false')).toBe(true);
    expect(element.querySelector('.train')).toBeNull();
  });

  it('colours each train as it is coloured among all the trains, when it lists only some', async () => {
    const { pills, fixture, host } = await render();
    const all = [coalExpress, shunter, shuttle, ghostRun, nameless, oreRun];
    host.trains.set([shuttle, oreRun]);
    host.allTrains.set(all);
    await fixture.whenStable();

    const colours = trainColours(all);
    expect(pills().map((pill) => pill.style.getPropertyValue('--train'))).toEqual([
      colours.get(shuttle.id),
      colours.get(oreRun.id),
    ]);
    expect(colours.get(shuttle.id)).not.toBe(trainColours([shuttle, oreRun]).get(shuttle.id));
  });

  it('names a held-up train it does not list, from all the trains', async () => {
    const { pick, host, fixture, element } = await render();
    const throughLine: TrainRiskResponse = {
      ...riskAt('trainStationOnAThroughLine', 'Coal Mine', 'Copper Hill', 't9'),
      heldUp: ['coal'],
    };
    host.allTrains.set(host.trains());
    host.trains.set([{ ...oreRun, risks: [throughLine], riskCount: 1 }]);
    await fixture.whenStable();

    await pick('Ore Run');

    expect(element.querySelector('.risks li')?.textContent).toContain('held up: Coal Express');
  });

  it('chooses a train when its row is clicked, and lets go of it on a second click', async () => {
    const { pick, pills, host } = await render();

    await pick('Shunter');
    expect(host.chosen()).toBe('shunter');
    expect(pills()[1].getAttribute('aria-expanded')).toBe('true');

    await pick('Shunter');
    expect(host.chosen()).toBeNull();
  });

  it("folds a chosen train's details open right below its row, and folds them back when another is chosen", async () => {
    const { pick, pills, element } = await render();

    await pick('Coal Express');
    const opened = element.querySelector('.train');
    expect(opened?.previousElementSibling).toBe(pills()[0]);
    expect(pills()[0].getAttribute('aria-controls')).toBe(opened?.id);

    await pick('Shunter');
    expect(element.querySelectorAll('.train').length).toBe(1);
    expect(element.querySelector('.train')?.previousElementSibling).toBe(pills()[1]);
    expect(pills()[0].getAttribute('aria-expanded')).toBe('false');

    await pick('Shunter');
    expect(element.querySelector('.train')).toBeNull();
  });

  it("shows a chosen train's name, length and two-headedness", async () => {
    const { pick, text } = await render();

    await pick('Coal Express');

    expect(text('.train h3')).toMatch(/^Coal Express · 64 m/);
    expect(text('.train h3 .badge')).toBe('two-headed');
  });

  it('names a train the save holds no name for an unnamed train', async () => {
    const { pick, text } = await render();

    await pick('Unnamed train');

    expect(text('.train h3')).toMatch(/^Unnamed train · 16 m/);
  });

  it('says nothing of two-headedness on a train with a locomotive facing one way', async () => {
    const { pick, element } = await render();

    await pick('Shuttle');

    expect(element.querySelector('.train .badge')).toBeNull();
  });

  it('shows the locomotives and wagons front first, each 16 m to scale, a locomotive pointing the way it faces, forwards to the left', async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    const vehicles = [...element.querySelectorAll<HTMLElement>('.to-scale .vehicle')];
    expect(vehicles.map((vehicle) => vehicle.textContent?.trim())).toEqual(['◀L', 'F', 'F', 'L▶']);
    expect(vehicles.map((vehicle) => vehicle.title)).toEqual([
      'Locomotive, facing forwards',
      'Freight wagon',
      'Freight wagon',
      'Locomotive, facing backwards',
    ]);
    expect(new Set(vehicles.map((vehicle) => vehicle.style.width))).toEqual(new Set(['48px']));
  });

  it("lists a chosen train's timetable stops in order", async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    expect(
      [...element.querySelectorAll('.stops li')].map((stop) => stop.textContent?.trim()),
    ).toEqual(['Coal Mine', 'Copper Hill', 'Steel Works']);
    expect(element.querySelector('.no-route')).toBeNull();
  });

  it('keeps a stop whose train station is gone in the timetable, named so, and lists its legs not predicted rather than saying it has no route', async () => {
    const { pick, element } = await render();

    await pick('Ghost Run');

    expect(
      [...element.querySelectorAll('.stops li')].map((stop) => stop.textContent?.trim()),
    ).toEqual(['Coal Mine', 'a stop no longer built']);
    expect(element.querySelector('.stops li.gone')?.textContent?.trim()).toBe(
      'a stop no longer built',
    );
    expect(element.querySelector('.no-route')).toBeNull();
    expect(element.querySelectorAll('.unpredictable li')).toHaveLength(2);
  });

  it('names each leg of the route that is not predicted, and why', async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    expect(
      [...element.querySelectorAll('.unpredictable li')].map((leg) =>
        leg.textContent?.replace(/\s+/g, ' ').trim(),
      ),
    ).toEqual([
      'Copper Hill → Steel Works not predicted: two routes of equal length',
      'Steel Works → Coal Mine not predicted: no way there',
      'Coal Mine → a stop no longer built not predicted: its train station is gone',
    ]);
  });

  it('names no leg when every leg is predicted', async () => {
    const { pick, element } = await render();

    await pick('Shuttle');

    expect(element.querySelector('.unpredictable')).toBeNull();
  });

  it('says a train without a timetable has no route', async () => {
    const { pick, text } = await render();

    await pick('Shunter');

    expect(text('.no-route')).toBe('No timetable: it has no route.');
  });

  it('says a train whose timetable has a single stop has no route', async () => {
    const { pick, text } = await render();

    await pick('Shuttle');

    expect(text('.no-route')).toBe('One stop, at Coal Mine: it has no route.');
  });

  it('shows each train its risk count beside it', async () => {
    const { pills } = await render();

    expect(
      pills().map((pill) => pill.querySelector('.risk-count')?.getAttribute('aria-label')),
    ).toEqual(['0 risks', '0 risks', '0 risks', '0 risks', '0 risks', '2 risks']);
    expect(pills()[5].querySelector('.risk-count')?.textContent?.trim()).toBe('2');
  });

  it("lists the chosen train's risks in order, each with its leg and where it sits", async () => {
    const { pick, element } = await render();

    await pick('Ore Run');

    const risks = [...element.querySelectorAll<HTMLElement>('.risks li')].map((risk) =>
      risk.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(risks).toEqual([
      'No path · Steel Works → Coal Mine · Train station at 1,200, -350',
      'Station unreachable with signals · Coal Mine → Copper Hill · Train station at 1,200, -350',
    ]);
    expect(element.querySelector<HTMLElement>('.risks li')?.title).toBe('No path, in a line.');
  });

  it('lists the risks of one kind in order along the route', async () => {
    const { pick, host, fixture, element } = await render();
    host.trains.update((trains) => [
      ...trains.filter((train) => train.id !== 'ore'),
      {
        ...oreRun,
        risks: [
          riskAt('noPath', 'Steel Works', 'Coal Mine', 't9'),
          riskAt('noPath', 'Copper Hill', 'Steel Works', 't3'),
          riskAt('noPath', 'Nowhere', 'Copper Hill', 'not on the route'),
        ],
        riskCount: 3,
      },
    ]);
    await fixture.whenStable();

    await pick('Ore Run');

    const risks = [...element.querySelectorAll<HTMLElement>('.risks li')].map((risk) =>
      risk.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(risks).toEqual([
      'No path · Copper Hill → Steel Works · Train station at 1,200, -350',
      'No path · Steel Works → Coal Mine · Train station at 1,200, -350',
      'No path · Nowhere → Copper Hill · Train station at 1,200, -350',
    ]);
  });

  it('places a wait cycle at its blocks, with every number it carries', async () => {
    const { pick, host, fixture, element } = await render();
    const waitCycle: TrainRiskResponse = {
      kind: 'waitCycle',
      trains: ['coal', 'ore'],
      from: null,
      to: null,
      site: 'blocks',
      sitsAt: 't3',
      tracks: ['t3', 't4'],
      position: { x: 1200.4, y: -350, z: 0 },
      numbers: [
        { name: 'blocks', unit: null, value: 2 },
        { name: 'trains', unit: null, value: 2 },
      ],
      heldUp: [],
      standing: null,
    };
    host.trains.update((trains) =>
      trains.map((train) =>
        train.id === 'ore' ? { ...train, risks: [...train.risks, waitCycle], riskCount: 3 } : train,
      ),
    );
    await fixture.whenStable();

    await pick('Ore Run');

    expect(element.querySelectorAll('.risks li')[2].textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Wait cycle · Blocks at 1,200, -350 · 2 blocks · 2 trains · trains: Coal Express, Ore Run',
    );
  });

  it('picks a risk when its place is clicked, and offers no place to click for a risk without one', async () => {
    const { pick, element, fixture, host } = await render();
    host.trains.update((trains) =>
      trains.map((train) =>
        train.id === 'ore'
          ? {
              ...train,
              risks: [
                ...train.risks,
                { ...riskAt('noPath', 'Coal Mine', 'Steel Works', 't9'), position: null },
              ],
              riskCount: 3,
            }
          : train,
      ),
    );
    await fixture.whenStable();
    await pick('Ore Run');

    const places = [...element.querySelectorAll<HTMLButtonElement>('.risks li button.place')];
    expect(places.map((place) => place.textContent?.trim())).toEqual([
      'Train station at 1,200, -350',
      'Train station at 1,200, -350',
    ]);
    expect(element.querySelector('.risks')?.textContent).toContain(
      'Train station, place not known (on no track the save still holds)',
    );
    places[1].click();
    await fixture.whenStable();

    expect(host.picked()).toBe(oreRun.risks[1]);
    expect(places.map((place) => place.getAttribute('aria-pressed'))).toEqual(['false', 'true']);
  });

  it('offers a See in 3D link under the picked risk when the page gives one', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const { pick, element, fixture, host } = await render();
    await pick('Ore Run');
    const places = () => [...element.querySelectorAll<HTMLButtonElement>('.risks li button.place')];
    places()[1].click();
    await fixture.whenStable();
    expect(element.querySelector('a.see-in-3d')).toBeNull();

    host.seeIn3d.set({
      route: ['/snapshots', 's1', 'area'],
      query: { x0: '1', y0: '2', x1: '3', y1: '4', trainRisk: 'noPath', at: 't5', train: 'ore' },
    });
    await fixture.whenStable();

    const links = element.querySelectorAll<HTMLAnchorElement>('a.see-in-3d');
    expect(links).toHaveLength(1);
    expect(links[0].closest('li')).toBe(places()[1].closest('li'));
    expect(links[0].getAttribute('href')).toBe(
      '/snapshots/s1/area?x0=1&y0=2&x1=3&y1=4&trainRisk=noPath&at=t5&train=ore',
    );
  });

  it('lets go of a risk picked again', async () => {
    const { pick, element, fixture, host } = await render();
    await pick('Ore Run');
    const place = () => element.querySelector<HTMLButtonElement>('.risks li button.place')!;

    place().click();
    await fixture.whenStable();
    place().click();
    await fixture.whenStable();

    expect(host.picked()).toBeNull();
    expect(place().getAttribute('aria-pressed')).toBe('false');
  });

  it('names the signal a risk sits at, with its numbers', async () => {
    const { pick, element, fixture } = await render();
    const tooLong: TrainRiskResponse = {
      ...riskAt('doesNotFitAfterPathSignal', 'Copper Hill', 'Coal Mine', 't5'),
      site: 'signal',
      sitsAt: 'out of junction',
      numbers: [
        { name: 'train length', value: 64, unit: 'm' },
        { name: 'room', value: 40, unit: 'm' },
      ],
    };
    fixture.componentInstance.riskKinds.set([
      ...riskKinds(),
      {
        ...riskKinds()[0],
        kind: 'doesNotFitAfterPathSignal',
        title: "Train doesn't fit after a path signal",
      },
    ]);
    fixture.componentInstance.trains.update((trains) => [
      ...trains.slice(0, 5),
      { ...oreRun, risks: [tooLong], riskCount: 1 },
    ]);
    await fixture.whenStable();

    await pick('Ore Run');

    expect(element.querySelector('.risks li')?.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      "Train doesn't fit after a path signal · Copper Hill → Coal Mine · Signal at 1,200, -350 · train length: 64 m · room: 40 m",
    );
  });

  it('lists the minor kind last, naming the trains a train station on a through line holds up', async () => {
    const { pick, host, fixture, element } = await render();
    const throughLine: TrainRiskResponse = {
      ...riskAt('trainStationOnAThroughLine', 'Coal Mine', 'Copper Hill', 't9'),
      trains: ['ore', 'coal'],
      heldUp: ['coal'],
    };
    host.trains.update((trains) =>
      trains.map((train) =>
        train.id === 'ore'
          ? { ...train, risks: [throughLine, riskAt('noPath', 'Steel Works', 'Coal Mine', 't9')] }
          : train,
      ),
    );
    await fixture.whenStable();

    await pick('Ore Run');

    const risks = [...element.querySelectorAll<HTMLElement>('.risks li')].map((risk) =>
      risk.textContent?.replace(/\s+/g, ' ').trim(),
    );
    expect(risks).toEqual([
      'No path · Steel Works → Coal Mine · Train station at 1,200, -350',
      'Train station on a through line · Coal Mine → Copper Hill · Train station at 1,200, -350 · held up: Coal Express',
    ]);
  });

  it('says a chosen train with no risks has none', async () => {
    const { pick, text } = await render();

    await pick('Coal Express');

    expect(text('.risks')).toBe('No train risks found.');
  });

  it('says the train risks were not checked, and why, and counts none', async () => {
    const { pick, host, fixture, text, pills } = await render();
    host.notChecked.set('Read before trains were read.');
    await fixture.whenStable();

    await pick('Coal Express');

    expect(pills().some((pill) => pill.querySelector('.risk-count'))).toBe(false);
    expect(text('.risks')).toBe('Train risks not checked: Read before trains were read.');
  });
});
