import { TestBed } from '@angular/core/testing';

import { VehicleDetails } from './vehicle-details';
import { VehicleListing } from './vehicle-listing';
import { VehiclesTab } from './vehicles-tab';

function tabShowing(listing: VehicleListing): HTMLElement {
  const fixture = TestBed.createComponent(VehiclesTab);
  fixture.componentRef.setInput('listing', listing);
  fixture.detectChanges();
  return fixture.nativeElement;
}

const f1Details: VehicleDetails = {
  id: 'f1',
  name: 'f1',
  kind: 'Truck',
  error: null,
  stops: ['f1 coal fuel limited', 'far off station'],
  unpredictable: ['far off station → f1 coal fuel limited: no way there'],
  routeLength: '1486.8 m',
  roundTrip: '166.3 s',
  fuel: 'Coal',
  refuelsAt: ['f1 coal fuel limited, which hands out 0.0451 Coal a minute'],
};

function tabChoosing() {
  const fixture = TestBed.createComponent(VehiclesTab);
  fixture.componentRef.setInput('listing', {
    state: 'ready',
    vehicles: [{ id: 'f1', colour: '#26c6da', kind: 'Truck', name: 'f1', error: null }],
  } satisfies VehicleListing);
  fixture.detectChanges();
  const tab: HTMLElement = fixture.nativeElement;
  return { tab, fixture };
}

describe('VehiclesTab', () => {
  it('lists each vehicle with its swatch, name and kind', () => {
    const tab = tabShowing({
      state: 'ready',
      vehicles: [{ id: 'f1', colour: '#26c6da', kind: 'Truck', name: 'f1', error: null }],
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
      vehicles: [
        {
          id: 'e2',
          colour: '#26c6da',
          kind: 'Truck',
          name: 'Unnamed',
          error: 'Unable to reach station',
        },
        { id: 'f1', colour: '#ffca28', kind: 'Truck', name: 'f1', error: null },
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
    expect(tabShowing({ state: 'notRead' }).textContent).toContain("vehicles weren't read");
  });

  it('chooses a vehicle, and lets go when it is chosen again', () => {
    const { tab, fixture } = tabChoosing();

    tab.querySelector<HTMLButtonElement>('button.vehicle')!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.chosen()).toBe('f1');

    tab.querySelector<HTMLButtonElement>('button.vehicle')!.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.chosen()).toBeNull();
  });

  it('shows the chosen vehicles details under it', () => {
    const { tab, fixture } = tabChoosing();
    fixture.componentInstance.chosen.set('f1');
    fixture.componentRef.setInput('details', f1Details);
    fixture.detectChanges();

    const details = tab.querySelector<HTMLElement>('section.vehicle-details')!;
    expect([...details.querySelectorAll('ol.stops li')].map((stop) => stop.textContent)).toEqual([
      'f1 coal fuel limited',
      'far off station',
    ]);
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

  it('lets go of the chosen vehicle on Clear', () => {
    const { tab, fixture } = tabChoosing();
    fixture.componentInstance.chosen.set('f1');
    fixture.componentRef.setInput('details', f1Details);
    fixture.detectChanges();

    [...tab.querySelectorAll<HTMLButtonElement>('button')]
      .find((button) => button.textContent?.trim() === 'Clear')!
      .click();

    expect(fixture.componentInstance.chosen()).toBeNull();
  });

  it('says so when no vehicle drives by itself', () => {
    expect(tabShowing({ state: 'ready', vehicles: [] }).textContent).toContain(
      'No vehicle drives by itself',
    );
  });

  it('says what the page asks it to when no vehicle is listed', () => {
    const fixture = TestBed.createComponent(VehiclesTab);
    fixture.componentRef.setInput('listing', { state: 'ready', vehicles: [] });
    fixture.componentRef.setInput('none', 'No vehicle drives through this area.');
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('No vehicle drives through this area.');
  });
});
