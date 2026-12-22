import { TestBed } from '@angular/core/testing';

import { VehiclePathInfo } from './vehicle-path-info';

describe('VehiclePathInfo', () => {
  it('shows a paths type with its lines below it', () => {
    const fixture = TestBed.createComponent(VehiclePathInfo);
    fixture.componentRef.setInput('path', {
      id: 'main',
      type: 'Universal vehicle path',
      lines: ['Vehicles that can drive it: Truck', 'Average length: 40.0 m'],
    });
    fixture.detectChanges();
    const panel: HTMLElement = fixture.nativeElement;

    expect(panel.querySelector('h3')?.textContent).toBe('Universal vehicle path');
    expect([...panel.querySelectorAll('p')].map((line) => line.textContent)).toEqual([
      'Vehicles that can drive it: Truck',
      'Average length: 40.0 m',
    ]);
  });
});
