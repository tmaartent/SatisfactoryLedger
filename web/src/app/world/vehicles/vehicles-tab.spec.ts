import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { VehicleRiskResponse } from '../../api/models/vehicle-risk-response';
import { SeeIn3dLink } from '../area/see-in-3d';
import { VehicleChoice } from './vehicle-choice';
import { VehicleDetails } from './vehicle-details';
import { VehicleListing } from './vehicle-listing';
import { VehicleRiskFacts } from './vehicle-risk-facts';
import { VehiclesTab } from './vehicles-tab';

function tabOf(listing: VehicleListing) {
  const choice = {
    listing: signal(listing),
    asksToImportAgain: signal(false),
    standing: signal([]),
    chosen: signal<string | null>(null),
    route: signal(null),
    details: signal<VehicleDetails | null>(null),
    pickedRisk: signal<VehicleRiskResponse | null>(null),
    riskIn3d: signal<SeeIn3dLink | null>(null),
    riskFacts: signal<VehicleRiskFacts | null>(null),
    asksToShowTheRow: signal(false),
    select: () => undefined,
    vehiclesOver: () => null,
  } satisfies VehicleChoice;
  return { ...opened(choice), choice };
}

function opened(choice: VehicleChoice) {
  const fixture = TestBed.createComponent(VehiclesTab);
  fixture.componentRef.setInput('choice', choice);
  fixture.detectChanges();
  const tab: HTMLElement = fixture.nativeElement;
  return { tab, fixture };
}

const tabShowing = (listing: VehicleListing): HTMLElement => tabOf(listing).tab;

const f1Details: VehicleDetails = {
  id: 'f1',
  name: 'f1',
  kind: 'Truck',
  error: null,
  savedPlace: 'Stood outside this area when the game was saved',
  stops: ['f1 coal fuel limited', 'far off station'],
  unpredictable: ['far off station → f1 coal fuel limited: no way there'],
  risks: [],
  routeLength: '1486.8 m',
  roundTrip: '166.3 s',
  fuel: 'Coal',
  refuelsAt: ['f1 coal fuel limited, which hands out 0.0451 Coal a minute'],
};

const unreachable: VehicleRiskFacts = {
  risk: {
    kind: 'stationUnreachable',
    vehicles: ['f1', 'f2'],
    sitsAt: 'In',
    from: { node: 'node of Out', station: 'Out', name: 'Out', fluid: false },
    stop: { node: 'node of In', station: 'In', name: 'In', fluid: false },
    routeStops: [],
    position: { x: 0, y: 0, z: 0 },
    numbers: [],
    fluidStation: null,
    waits: [],
    docking: [],
    heldUp: [],
    fuelStop: null,
  },
  order: 'Stops the vehicle',
  title: 'Station unreachable',
  summary: 'No way leads there.',
  about: 'Out → In',
  place: 'In at 0, 0',
  numbers: [],
  sharedBy: 'f1, f2',
  vehicles: ['f1', 'f2'].map((name) => ({
    name,
    colour: '#26c6da',
    paths: new Set<string>(),
    stops: new Map<string, number[]>(),
  })),
  concerned: { label: 'Vehicles it concerns', those: [] },
};

const tabChoosing = () =>
  tabOf({
    state: 'ready',
    riskKinds: [],
    vehicles: [
      { id: 'f1', colour: '#26c6da', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
    ],
  });

const ImportAgain = 'Import the save again to see where the vehicles stood';

describe('VehiclesTab', () => {
  it('says that importing the save again shows where the vehicles stood when the snapshot lacks their saved places', () => {
    const { tab, fixture, choice } = tabChoosing();
    expect(tab.textContent).not.toContain(ImportAgain);

    choice.asksToImportAgain.set(true);
    fixture.detectChanges();

    expect(tab.textContent).toContain(ImportAgain);
    expect(tab.querySelectorAll('ul.fleet > li')).toHaveLength(1);
  });

  it('lists each vehicle with its swatch, name and kind', () => {
    const tab = tabShowing({
      state: 'ready',
      riskKinds: [],
      vehicles: [
        { id: 'f1', colour: '#26c6da', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
      ],
    });

    const row = tab.querySelector<HTMLElement>('ul[aria-label="Vehicles"] li')!;
    expect(row.textContent).toContain('f1');
    expect(row.textContent).toContain('Truck');
    expect(row.style.getPropertyValue('--vehicle')).toBe('#26c6da');
    expect(row.querySelector('.swatch')).not.toBeNull();
  });

  it('shows a vehicles saved error as a red icon in the games wording', () => {
    const tab = tabShowing({
      state: 'ready',
      riskKinds: [],
      vehicles: [
        {
          id: 'e2',
          colour: '#26c6da',
          kind: 'Truck',
          name: 'Unnamed',
          error: 'Unable to reach station',
          riskCount: 1,
        },
        { id: 'f1', colour: '#ffca28', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
      ],
    });

    const errors = tab.querySelectorAll('.error');
    expect(errors).toHaveLength(1);
    expect(errors[0].textContent).toContain('Unable to reach station');
    expect(errors[0].querySelector('mat-icon')?.textContent).toBe('error');
  });

  it('says the vehicles are being worked out', () => {
    expect(tabShowing({ state: 'pending' }).textContent).toContain('being worked out');
  });

  it('says why the vehicles could not be worked out', () => {
    expect(
      tabShowing({ state: 'failed', reason: 'A path looped into itself' }).textContent,
    ).toContain("The vehicles couldn't be worked out: A path looped into itself");
  });

  it('says a snapshot without vehicle paths had its vehicles not read', () => {
    expect(tabShowing({ state: 'notRead', risksNotChecked: null }).textContent).toContain(
      "vehicles weren't read",
    );
  });

  it('chooses a vehicle, and lets go when it is chosen again', () => {
    const { tab, fixture, choice } = tabChoosing();

    tab.querySelector<HTMLButtonElement>('button.vehicle')!.click();
    fixture.detectChanges();
    expect(choice.chosen()).toBe('f1');

    tab.querySelector<HTMLButtonElement>('button.vehicle')!.click();
    fixture.detectChanges();
    expect(choice.chosen()).toBeNull();
  });

  describe('a vehicle selected outside the list', () => {
    const scrolledTo: Element[] = [];
    const itsRow = (tab: HTMLElement) => tab.querySelector('button.vehicle');

    beforeEach(() => {
      scrolledTo.length = 0;
      Element.prototype.scrollIntoView = function () {
        scrolledTo.push(this);
      };
    });

    afterEach(() => {
      Reflect.deleteProperty(Element.prototype, 'scrollIntoView');
    });

    it('has the details it unfolds scrolled into view, and then its row', () => {
      const { tab, fixture, choice } = tabChoosing();
      expect(scrolledTo).toEqual([]);

      choice.chosen.set('f1');
      choice.details.set(f1Details);
      choice.asksToShowTheRow.set(true);
      fixture.detectChanges();

      expect(scrolledTo).toEqual([tab.querySelector('section.vehicle-details'), itsRow(tab)]);
    });

    it('has its row scrolled into view when the selection opens the tab, and not when the tab is opened again', () => {
      const { fixture, choice } = tabChoosing();
      fixture.destroy();
      choice.chosen.set('f1');
      choice.asksToShowTheRow.set(true);

      const first = opened(choice);
      expect(scrolledTo).toEqual([itsRow(first.tab)]);

      first.fixture.destroy();
      scrolledTo.length = 0;
      opened(choice);
      expect(scrolledTo).toEqual([]);
    });

    it('has its row scrolled into view again when it is selected again', () => {
      const { tab, fixture, choice } = tabChoosing();
      choice.chosen.set('f1');
      choice.asksToShowTheRow.set(true);
      fixture.detectChanges();
      scrolledTo.length = 0;

      choice.asksToShowTheRow.set(true);
      fixture.detectChanges();

      expect(scrolledTo).toEqual([itsRow(tab)]);
    });

    it('moves nothing in the list once it was let go there', () => {
      const { fixture, choice } = tabChoosing();
      choice.asksToShowTheRow.set(true);
      fixture.detectChanges();

      expect(scrolledTo).toEqual([]);
    });
  });

  it('shows the chosen vehicles details under it', () => {
    const { tab, fixture, choice } = tabChoosing();
    choice.chosen.set('f1');
    choice.details.set(f1Details);
    fixture.detectChanges();

    const details = tab.querySelector<HTMLElement>('section.vehicle-details')!;
    expect([...details.querySelectorAll('ol.stops li')].map((stop) => stop.textContent)).toEqual([
      'f1 coal fuel limited',
      'far off station',
    ]);
    expect(details.textContent).toContain('Stood outside this area when the game was saved');
    expect(details.textContent).toContain('1486.8 m');
    expect(details.textContent).toContain('166.3 s');
    expect(details.textContent).toContain('Coal');
    expect(details.querySelector('.refuels-at')?.textContent).toContain(
      'f1 coal fuel limited, which hands out 0.0451 Coal a minute',
    );
    expect(details.querySelector('.unpredictable')?.textContent).toContain(
      'far off station → f1 coal fuel limited: no way there',
    );
    expect(tab.querySelector('button.vehicle')?.getAttribute('aria-expanded')).toBe('true');
  });

  it('counts the risks of each vehicle', () => {
    const tab = tabShowing({
      state: 'ready',
      riskKinds: [],
      vehicles: [
        { id: 'e2', colour: '#26c6da', kind: 'Truck', name: 'e2', error: null, riskCount: 1 },
        { id: 'f1', colour: '#ffca28', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
      ],
    });

    const counts = [...tab.querySelectorAll('.risk-count')];
    expect(counts.map((count) => count.getAttribute('aria-label'))).toEqual(['1 risk', '0 risks']);
  });

  it('lists the risks of the chosen vehicle, with its saved error still shown', () => {
    const { tab, fixture, choice } = tabChoosing();
    choice.chosen.set('f1');
    choice.details.set({
      ...f1Details,
      error: 'Vehicle has spent too long waiting for a junction',
      risks: [unreachable],
    });
    fixture.detectChanges();

    const details = tab.querySelector<HTMLElement>('section.vehicle-details')!;
    const risk = details.querySelector('ol.risks li')!;
    expect(risk.textContent?.replace(/\s+/g, ' ').trim()).toBe(
      'Station unreachable · Out → In · In at 0, 0 · vehicles: f1, f2',
    );
    expect(details.querySelector('.error')?.textContent).toContain('waiting for a junction');
  });

  it('chooses a risk by its place, and lets go of it on a second click', () => {
    const { tab, fixture, choice } = tabChoosing();
    choice.chosen.set('f1');
    choice.details.set({ ...f1Details, risks: [unreachable] });
    fixture.detectChanges();
    const place = tab.querySelector<HTMLButtonElement>('ol.risks button.place')!;

    place.click();
    fixture.detectChanges();
    expect(choice.pickedRisk()).toBe(unreachable.risk);
    expect(place.getAttribute('aria-pressed')).toBe('true');

    place.click();
    expect(choice.pickedRisk()).toBeNull();
  });

  it("shows the picked risk's card above the vehicles, with See in 3D only where the page asks for it", () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const { tab, fixture, choice } = tabChoosing();
    const card = () => tab.querySelector('section[aria-label="Chosen vehicle risk"]');
    choice.riskIn3d.set({ route: ['/there'], query: { at: 'In' } });
    fixture.detectChanges();
    expect(card()).toBeNull();

    choice.riskFacts.set(unreachable);
    fixture.detectChanges();
    expect(card()?.querySelector('h3')?.textContent).toBe('Station unreachable');
    expect(card()?.querySelector('a')).toBeNull();

    fixture.componentRef.setInput('seeIn3d', true);
    fixture.detectChanges();
    expect(card()?.querySelector('a')?.getAttribute('href')).toBe('/there?at=In');
  });

  it('lets go of the picked risk on Clear', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const { tab, fixture, choice } = tabChoosing();
    choice.pickedRisk.set(unreachable.risk);
    choice.riskFacts.set(unreachable);
    fixture.detectChanges();

    tab
      .querySelector<HTMLButtonElement>('section[aria-label="Chosen vehicle risk"] button')
      ?.click();

    expect(choice.pickedRisk()).toBeNull();
  });

  it('says why the vehicle risks were not checked', () => {
    const tab = tabShowing({ state: 'notRead', risksNotChecked: 'import the save again' });

    expect(tab.textContent).toContain('Vehicle risks not checked: import the save again');
  });

  it('says why a kind of vehicle risk was not checked, above the vehicles', () => {
    const tab = tabShowing({
      state: 'ready',
      riskKinds: [
        {
          kind: 'waitCycleAtIntersections',
          title: 'Wait cycle at intersections',
          summary: 'They wait for each other.',
          source: 'Truck Test World',
          sourceUrl: 'https://example.test',
          order: 'stopsLaterOrCanLock',
          count: 0,
          notCheckedBecause: '1 legacy path was skipped.',
        },
      ],
      vehicles: [
        { id: 'f1', colour: '#26c6da', kind: 'Truck', name: 'f1', error: null, riskCount: 0 },
      ],
    });

    const notChecked = tab.querySelector('app-kinds-not-checked:has(+ ul)');
    expect(notChecked?.querySelector('summary')?.textContent?.trim()).toBe(
      'Not fully checked: Wait cycle at intersections',
    );
    expect(notChecked?.querySelector('li')?.textContent?.trim()).toBe('1 legacy path was skipped.');
  });

  it('says so when no vehicle drives by itself', () => {
    expect(tabShowing({ state: 'ready', vehicles: [], riskKinds: [] }).textContent).toContain(
      'No vehicle drives by itself',
    );
  });

  it('says what the page asks it to when no vehicle is listed', () => {
    const { tab, fixture } = tabOf({ state: 'ready', vehicles: [], riskKinds: [] });
    fixture.componentRef.setInput('none', 'No vehicle drives through this area.');
    fixture.detectChanges();

    expect(tab.textContent).toContain('No vehicle drives through this area.');
  });
});
