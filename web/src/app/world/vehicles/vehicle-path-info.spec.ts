import { TestBed } from '@angular/core/testing';

import { ListedVehicle } from './vehicle-listing';
import { VehiclePathInfo } from './vehicle-path-info';

describe('VehiclePathInfo', () => {
  const listed = (id: string, marks: Partial<ListedVehicle> = {}): ListedVehicle => ({
    id,
    name: id,
    kind: 'Truck',
    colour: '#26c6da',
    error: null,
    riskCount: 0,
    ...marks,
  });

  function card(vehicles: readonly ListedVehicle[] | null, listsVehicles = true) {
    const fixture = TestBed.createComponent(VehiclePathInfo);
    const pressed: string[] = [];
    fixture.componentInstance.vehiclePressed.subscribe((vehicle) => pressed.push(vehicle));
    fixture.componentRef.setInput('path', {
      facts: {
        id: 'main',
        type: 'Universal vehicle path',
        lines: ['Vehicles that can drive it: Truck', 'Average length: 40.0 m'],
      },
      vehicles,
    });
    fixture.componentRef.setInput('listsVehicles', listsVehicles);
    fixture.detectChanges();
    const panel: HTMLElement = fixture.nativeElement;
    return { panel, pressed, names: () => [...panel.querySelectorAll('button')] };
  }

  it('shows a paths type with its lines below it', () => {
    const { panel } = card([]);

    expect(panel.querySelector('h3')?.textContent).toBe('Universal vehicle path');
    expect([...panel.querySelectorAll('p')].map((line) => line.textContent).slice(0, 2)).toEqual([
      'Vehicles that can drive it: Truck',
      'Average length: 40.0 m',
    ]);
  });

  it('lists the vehicles whose route drives over the path, with their name, type and colour', () => {
    const { names } = card([
      listed('coal'),
      listed('water', { name: 'Unnamed', kind: 'Fluid truck', colour: '#ffd32a' }),
    ]);

    expect(
      names().map((button) => [
        button.querySelector('.name')?.textContent,
        button.querySelector('.kind')?.textContent,
        button.querySelector<HTMLElement>('.swatch')?.style.getPropertyValue('--vehicle'),
      ]),
    ).toEqual([
      ['coal', 'Truck', '#26c6da'],
      ['Unnamed', 'Fluid truck', '#ffd32a'],
    ]);
  });

  it('tells which vehicle is pressed', () => {
    const { names, pressed } = card([listed('coal'), listed('water')]);

    names()[1].click();

    expect(pressed).toEqual(['water']);
  });

  it('says so when no vehicles route drives over the path', () => {
    const { panel, names } = card([]);

    expect(panel.textContent).toContain("No vehicle's route drives here");
    expect(names()).toEqual([]);
  });

  it("doesn't claim that no route drives there when the vehicles aren't known", () => {
    const { panel } = card(null);

    expect(panel.textContent).toContain("Which vehicles drive here isn't known");
    expect(panel.textContent).not.toContain("No vehicle's route drives here");
  });

  it('says nothing about vehicles in a view that has no list of them', () => {
    const { panel, names } = card([listed('coal')], false);

    expect(panel.querySelectorAll('p')).toHaveLength(2);
    expect(names()).toEqual([]);
  });
});
