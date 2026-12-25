import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { DronePortResponse } from '../../api/models/drone-port-response';
import { DronesResponse } from '../../api/models/drones-response';
import { DroneListing, droneListing } from './drone-listing';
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
  return [...(list?.children ?? [])].map((row) => row.textContent?.trim());
}

function tabShowing(listing: DroneListing): HTMLElement {
  return tabOf(listing).tab;
}

function tabOf(listing: DroneListing) {
  const choice = {
    listing: signal(listing),
    chosen: signal<string | null>(null),
    asksToShowTheRow: signal(false),
  };
  const fixture = TestBed.createComponent(DronesTab);
  fixture.componentRef.setInput('choice', choice);
  fixture.detectChanges();
  const tab: HTMLElement = fixture.nativeElement;
  const rows = () =>
    [...tab.querySelectorAll('button')].map((row) => [
      row.getAttribute('aria-pressed'),
      row.querySelector<HTMLElement>('.swatch')?.style.background,
    ]);
  return { fixture, tab, choice, rows };
}

const answered = (drones: DronesResponse['drones']): DroneListing =>
  droneListing({ holdsDrones: true, drones, ports: [ironHub, copper, nameless] }, null);

describe('DronesTab', () => {
  it('lists a row per drone, from its home port to the port it flies to, in the order of the answer', () => {
    const listing = answered([
      { id: 'c', home: copper, pairedWith: ironHub, queueing: null },
      { id: 'i', home: ironHub, pairedWith: nameless, queueing: null },
    ]);

    expect(rowsOf(listing)).toEqual(['Copper Outpost → Iron Hub', 'Iron Hub → Unnamed']);
  });

  it('chooses a drone on its row and lets it go on the same row, its swatch in the colour of its line', () => {
    const { fixture, tab, choice, rows } = tabOf(
      answered([
        { id: 'c', home: copper, pairedWith: ironHub, queueing: null },
        { id: 'i', home: ironHub, pairedWith: copper, queueing: null },
      ]),
    );
    const white = ['false', 'rgb(255, 255, 255)'];
    expect(rows()).toEqual([white, white]);

    tab.querySelectorAll('button')[1].click();
    fixture.detectChanges();
    expect(choice.chosen()).toBe('i');
    expect(rows()).toEqual([white, ['true', 'rgb(255, 235, 59)']]);

    tab.querySelectorAll('button')[1].click();
    fixture.detectChanges();
    expect(choice.chosen()).toBeNull();
    expect(rows()).toEqual([white, white]);
  });

  it('scrolls to the row of a drone chosen on the map, once', () => {
    const { fixture, tab, choice } = tabOf(
      answered([{ id: 'c', home: copper, pairedWith: ironHub, queueing: null }]),
    );
    const scrolled = vi.fn();
    tab.querySelector('button')!.scrollIntoView = scrolled;

    choice.chosen.set('c');
    choice.asksToShowTheRow.set(true);
    fixture.detectChanges();

    expect(scrolled).toHaveBeenCalledOnce();
    expect(choice.asksToShowTheRow()).toBe(false);
  });

  it('leaves out a drone whose port has no pairing: it has no flight', () => {
    const listing = answered([
      { id: 'c', home: copper, pairedWith: ironHub, queueing: null },
      { id: 'i', home: ironHub, pairedWith: null, queueing: null },
    ]);

    expect(rowsOf(listing)).toEqual(['Copper Outpost → Iron Hub']);
  });

  it.each([
    [594.96, 'Was queueing at Iron Hub for 9 min 55 s'],
    [59.6, 'Was queueing at Iron Hub for 1 min 0 s'],
    [12.2, 'Was queueing at Iron Hub for 12 s'],
  ])('says of a drone that was queueing for %d s where and how long, muted', (seconds, fact) => {
    const tab = tabShowing(
      answered([
        { id: 'c', home: copper, pairedWith: ironHub, queueing: { port: ironHub, seconds } },
      ]),
    );

    expect(tab.querySelector('li .muted')?.textContent?.trim()).toBe(fact);
  });

  it('says so when no drone flies between two ports', () => {
    const tab = tabShowing(
      answered([{ id: 'i', home: ironHub, pairedWith: null, queueing: null }]),
    );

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

  it('asks to import the save again for a snapshot from before drones were read', () => {
    const tab = tabShowing(droneListing({ holdsDrones: false, drones: [], ports: [] }, null));

    expect(tab.textContent).toContain('Import the save again');
  });
});
