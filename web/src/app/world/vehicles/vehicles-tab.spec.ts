import { TestBed } from '@angular/core/testing';

import { VehicleListing } from './vehicle-listing';
import { VehiclesTab } from './vehicles-tab';

function tabShowing(listing: VehicleListing): HTMLElement {
  const fixture = TestBed.createComponent(VehiclesTab);
  fixture.componentRef.setInput('listing', listing);
  fixture.detectChanges();
  return fixture.nativeElement;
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

  it('says so when no vehicle drives by itself', () => {
    expect(tabShowing({ state: 'ready', vehicles: [] }).textContent).toContain(
      'No vehicle drives by itself',
    );
  });
});
