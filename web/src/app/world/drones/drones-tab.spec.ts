import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { DronePortResponse } from '../../api/models/drone-port-response';
import { DroneResponse } from '../../api/models/drone-response';
import { DroneRiskKind } from '../../api/models/drone-risk-kind';
import { DroneRiskOrder } from '../../api/models/drone-risk-order';
import { DronesResponse } from '../../api/models/drones-response';
import { DroneListing, droneListing, ListedDroneRisk } from './drone-listing';
import { DronesTab } from './drones-tab';

const port = (id: string, name: string): DronePortResponse => ({
  id,
  name,
  position: { x: 0, y: 0, z: 0 },
});

const ironHub = port('iron', 'Iron Hub');
const copper = port('copper', 'Copper Outpost');
const nameless = port('nameless', '');

function rowsOf(listing: DroneListing): (string | undefined)[] {
  const list = tabShowing(listing).querySelector('ul[aria-label="Drones"]');
  return [...(list?.children ?? [])].map((row) =>
    row.querySelector('.flight')?.textContent?.trim(),
  );
}

function tabShowing(listing: DroneListing): HTMLElement {
  return tabOf(listing).tab;
}

function tabOf(listing: DroneListing) {
  const choice = {
    listing: signal(listing),
    chosen: signal<string | null>(null),
    pickedRisk: signal<ListedDroneRisk | null>(null),
    asksToShowTheRow: signal(false),
  };
  const fixture = TestBed.createComponent(DronesTab);
  fixture.componentRef.setInput('choice', choice);
  fixture.detectChanges();
  const tab: HTMLElement = fixture.nativeElement;
  const press = (button: string, index = 0) => {
    tab.querySelectorAll<HTMLButtonElement>(button)[index].click();
    fixture.detectChanges();
  };
  const rows = () =>
    [...tab.querySelectorAll<HTMLElement>('ul[aria-label="Drones"] > li')].map((row) => [
      row.querySelector('.row')?.getAttribute('aria-expanded'),
      row.style.getPropertyValue('--drone'),
    ]);
  return { fixture, tab, choice, rows, press };
}

const titled = (
  kind: DroneRiskKind,
  title: string,
  order: DroneRiskOrder = 'stopsTheDrone',
): DronesResponse['riskKinds'][number] => ({
  kind,
  title,
  summary: `What a ${title.toLowerCase()} means.`,
  source: 'the owner',
  sourceUrl: 'https://example.org',
  order,
  count: 1,
  notCheckedBecause: null,
});

const everyKind = [
  titled('portWithoutPower', 'Port without power'),
  titled('droneWithoutPairing', 'Drone without a pairing'),
  titled('pairingWithoutDrone', 'Pairing without a drone'),
  titled('noFuelAtEitherPort', 'No fuel at either port', 'stopsItLater'),
  titled('crowdedPort', 'Crowded port', 'delaysOrWastes'),
  titled('nothingToCarry', 'Nothing to carry', 'delaysOrWastes'),
];

const flying = (
  id: string,
  home: DronePortResponse,
  pairedWith: DronePortResponse | null,
  riskIndexes: number[] = [],
): DroneResponse => ({
  id,
  home,
  pairedWith,
  queueing: null,
  riskIndexes,
});

const answered = (
  drones: DroneResponse[],
  risks: DronesResponse['risks'] = [],
  ports: DronesResponse['ports'] = [],
  riskKinds = everyKind,
): DroneListing =>
  droneListing(
    { holdsDrones: true, drones, ports, risks, riskKinds, risksNotCheckedBecause: null },
    null,
  );

describe('DronesTab', () => {
  it('lists a row per drone, from its home port to the port it flies to, in the order of the answer', () => {
    const listing = answered([flying('c', copper, ironHub), flying('i', ironHub, nameless)]);

    expect(rowsOf(listing)).toEqual(['Copper Outpost → Iron Hub', 'Iron Hub → Unnamed']);
  });

  it('gives each drone a colour of its own, opens a chosen one on its row and folds it on the same row, in the same colour', () => {
    const { tab, choice, rows, press } = tabOf(
      answered([flying('c', copper, ironHub), flying('i', ironHub, copper)]),
    );
    const [ofCopper, ofIron] = ['#26c6da', '#ffca28'];
    const folded = [
      ['false', ofCopper],
      ['false', ofIron],
    ];
    const folds = () => [...tab.querySelectorAll('.fold')].map((fold) => fold.textContent);
    expect(rows()).toEqual(folded);
    expect(folds()).toEqual(['▸', '▸']);

    press('.row', 1);
    expect(choice.chosen()).toBe('i');
    expect(rows()).toEqual([folded[0], ['true', ofIron]]);
    expect(folds()).toEqual(['▸', '▾']);
    const details = tab.querySelector('section[aria-label="Chosen drone"]');
    expect(details?.textContent).toContain('No drone risks found.');
    expect(tab.querySelectorAll('.row')[1].getAttribute('aria-controls')).toBe(details?.id);

    press('.row', 1);
    expect(choice.chosen()).toBeNull();
    expect(rows()).toEqual(folded);
    expect(tab.querySelector('section')).toBeNull();
  });

  it('scrolls to the row of a drone chosen on the map, once', () => {
    const { fixture, tab, choice } = tabOf(answered([flying('c', copper, ironHub)]));
    const scrolled = vi.fn();
    tab.querySelector('button')!.scrollIntoView = scrolled;

    choice.chosen.set('c');
    choice.asksToShowTheRow.set(true);
    fixture.detectChanges();

    expect(scrolled).toHaveBeenCalledOnce();
    expect(choice.asksToShowTheRow()).toBe(false);
  });

  it('leaves out a drone whose port has no pairing: it has no flight', () => {
    const listing = answered([flying('c', copper, ironHub), flying('i', ironHub, null)]);

    expect(rowsOf(listing)).toEqual(['Copper Outpost → Iron Hub']);
  });

  it.each([
    [594.96, 'Was queueing at Iron Hub for 9 min 55 s'],
    [59.6, 'Was queueing at Iron Hub for 1 min 0 s'],
    [12.2, 'Was queueing at Iron Hub for 12 s'],
  ])('says of a drone that was queueing for %d s where and how long, muted', (seconds, fact) => {
    const tab = tabShowing(
      answered([{ ...flying('c', copper, ironHub), queueing: { port: ironHub, seconds } }]),
    );

    expect(tab.querySelector('li .muted')?.textContent?.trim()).toBe(fact);
  });

  it('says on the row of a port without a pairing that its drone was queueing', () => {
    const tab = tabShowing(
      answered(
        [{ ...flying('i', ironHub, null), queueing: { port: copper, seconds: 12.2 } }],
        [{ kind: 'droneWithoutPairing', port: ironHub, numbers: [] }],
        [
          {
            port: ironHub,
            pairedWith: null,
            flatDistanceMetres: null,
            canRefuel: true,
            riskIndexes: [0],
          },
        ],
      ),
    );

    expect(tab.querySelector('li .flight')?.textContent?.trim()).toBe('Iron Hub');
    expect(tab.querySelector('li .queueing')?.textContent?.trim()).toBe(
      'Was queueing at Copper Outpost for 12 s',
    );
  });

  it('says so when no drone flies between two ports', () => {
    const tab = tabShowing(answered([flying('i', ironHub, null)]));

    expect(tab.textContent?.trim()).toBe('No drone flies between two ports in this snapshot.');
  });

  it('says while the drones are still being worked out', () => {
    const tab = tabShowing(droneListing(undefined, null));

    expect(tab.textContent).toContain('drones are being worked out');
    expect(tab.querySelector('mat-progress-bar')).toBeTruthy();
  });

  it('says why the drones could not be worked out', () => {
    const tab = tabShowing(droneListing(undefined, 'The layout holds no drone port hub'));

    expect(tab.textContent).toContain(
      "The drones couldn't be worked out: The layout holds no drone port hub",
    );
  });

  it('asks to import the save again for a snapshot from before drones were read, whose risks are not checked', () => {
    const notRead = droneListing(
      {
        holdsDrones: false,
        drones: [],
        ports: [],
        risks: [],
        riskKinds: everyKind,
        risksNotCheckedBecause: "The snapshot doesn't hold its drones",
      },
      null,
    );
    const tab = tabShowing(notRead);

    expect(tab.textContent).toContain('Import the save again');
    expect(tab.textContent).toContain(
      "Drone risks not checked: The snapshot doesn't hold its drones",
    );
  });

  describe('BR-A31: the drone risks', () => {
    const riskAt = (kind: DroneRiskKind, port: DronePortResponse) => ({ kind, port, numbers: [] });
    const powerAt = (port: DronePortResponse) => riskAt('portWithoutPower', port);
    const unpaired = (port: DronePortResponse) => riskAt('droneWithoutPairing', port);
    const aluminium = port('aluminium', 'Aluminium Works');

    it('puts the rows with a risk first, by first risk, then the port it is about, then the home port, a nameless one last, and the others after them by name', () => {
      const listing = answered(
        [
          flying('a', aluminium, copper),
          flying('c', copper, ironHub, [1]),
          flying('i', ironHub, copper, [1]),
          flying('u', nameless, copper, [0, 1]),
          flying('n', nameless, ironHub, [1]),
        ],
        [powerAt(copper), powerAt(ironHub), unpaired(aluminium)],
        [
          {
            port: aluminium,
            pairedWith: null,
            flatDistanceMetres: null,
            canRefuel: true,
            riskIndexes: [2],
          },
          {
            port: ironHub,
            pairedWith: null,
            flatDistanceMetres: null,
            canRefuel: true,
            riskIndexes: [],
          },
        ],
      );

      expect(rowsOf(listing)).toEqual([
        'Unnamed → Copper Outpost',
        'Copper Outpost → Iron Hub',
        'Iron Hub → Copper Outpost',
        'Unnamed → Iron Hub',
        'Aluminium Works',
        'Aluminium Works → Copper Outpost',
      ]);
    });

    it('says of each row its number of risks, its first risk with the port it is about, and of a port that it has no flight', () => {
      const { tab } = tabOf(
        answered(
          [flying('c', copper, ironHub, [0]), flying('i', ironHub, copper, [])],
          [powerAt(ironHub), powerAt(nameless), unpaired(nameless)],
          [
            {
              port: nameless,
              pairedWith: null,
              flatDistanceMetres: null,
              canRefuel: true,
              riskIndexes: [1, 2],
            },
          ],
        ),
      );

      const said = [...tab.querySelectorAll('li')].map((row) =>
        ['.flight', '.risk-count', '.first-risk', '.no-flight'].map((part) =>
          row.querySelector(part)?.textContent?.trim(),
        ),
      );
      expect(said).toEqual([
        ['Copper Outpost → Iron Hub', '1', 'Port without power · Iron Hub', undefined],
        ['Unnamed', '2', 'Port without power · Unnamed', 'no flight'],
        ['Iron Hub → Copper Outpost', '0', undefined, undefined],
      ]);
      expect(tab.querySelector('.risk-count')?.getAttribute('aria-label')).toBe('1 risk');
    });

    it('gives a drone with a risk and a port without a flight a colour of their own too', () => {
      const { rows } = tabOf(
        answered(
          [flying('c', copper, ironHub, [0]), flying('i', ironHub, copper)],
          [powerAt(copper), unpaired(nameless)],
          [
            {
              port: nameless,
              pairedWith: null,
              flatDistanceMetres: null,
              canRefuel: true,
              riskIndexes: [1],
            },
          ],
        ),
      );

      expect(rows().map(([, colour]) => colour)).toEqual(['#26c6da', '#9ccc65', '#ffca28']);
    });

    it.each([
      ['noFuelAtEitherPort' as const, 'Stops it later'],
      ['crowdedPort' as const, 'Delays or wastes'],
      ['nothingToCarry' as const, 'Delays or wastes'],
    ])('says of a chosen risk of the kind %s: %s', (kind, order) => {
      const { tab, press } = tabOf(
        answered([flying('c', copper, ironHub, [0])], [riskAt(kind, copper)]),
      );

      press('.row');
      press('.risks button');

      expect(tab.querySelector('section[aria-label="Chosen drone risk"]')?.textContent).toContain(
        order,
      );
    });

    it('says of a chosen crowded port how many drones use it and how busy its dock is', () => {
      const numbers = [
        { name: 'drones', value: 4, unit: null },
        { name: 'dock busy, at least', value: 118.9, unit: '%' },
      ];
      const { tab, press } = tabOf(
        answered(
          [flying('c', copper, ironHub, [0])],
          [{ ...riskAt('crowdedPort', ironHub), numbers }],
        ),
      );

      press('.row');
      press('.risks button');

      const figures = [...tab.querySelectorAll('app-chosen-risk p')].map((p) =>
        p.textContent?.trim(),
      );
      expect(figures).toEqual(expect.arrayContaining(['4 drones', 'dock busy, at least: 118.9 %']));
    });

    it('names a kind that was not checked at some ports above the rows, with a line per port', () => {
      const why = 'Not checked at Iron Hub: no fuel is known for the drone from Copper Outpost.';
      const kinds = everyKind.map((kind) =>
        kind.kind === 'crowdedPort' ? { ...kind, notCheckedBecause: `${why}\n${why}` } : kind,
      );
      const flights = [flying('c', copper, ironHub)];

      const notChecked = tabShowing(answered(flights, [], [], kinds)).querySelector('details');
      expect(notChecked?.querySelector('summary')?.textContent).toContain('Crowded port');
      expect([...notChecked!.querySelectorAll('li')].map((li) => li.textContent)).toEqual([
        why,
        why,
      ]);
      expect(tabShowing(answered(flights)).querySelector('details')).toBeNull();
    });

    it('lists all risks of the chosen row, tells of a chosen one what it means, without See in 3D, and lets go of it on Clear or the same risk', () => {
      const { tab, choice, press } = tabOf(
        answered([flying('c', copper, ironHub, [0, 1])], [powerAt(copper), powerAt(ironHub)], []),
      );
      expect(tab.querySelector('.risks')).toBeNull();

      press('.row');
      const risks = [...tab.querySelectorAll('.risks li')].map((risk) =>
        risk.textContent?.replace(/\s+/g, ' ').trim(),
      );
      expect(tab.querySelector('.first-risk')).toBeNull();
      expect(risks).toEqual([
        'Port without power · Copper Outpost',
        'Port without power · Iron Hub',
      ]);

      press('.risks button', 1);
      const chosenRisk = tab.querySelector('section[aria-label="Chosen drone risk"]');
      expect(chosenRisk?.textContent).toContain('Stops the drone');
      expect(chosenRisk?.textContent).toContain('What a port without power means.');
      expect(chosenRisk?.querySelector('strong')?.textContent).toBe('Iron Hub');
      expect(tab.querySelector('a')).toBeNull();
      expect(tab.querySelectorAll('.risks button[aria-pressed="true"]')).toHaveLength(1);

      press('.risks button', 1);
      expect(choice.pickedRisk()).toBeNull();

      press('.risks button', 0);
      press('section[aria-label="Chosen drone risk"] button');
      expect(choice.pickedRisk()).toBeNull();
    });
  });
});
