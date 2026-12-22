import { TestBed } from '@angular/core/testing';

import { VehiclePathFacts } from './vehicle-path-facts';
import { VehiclePathInfo } from './vehicle-path-info';

function shown(path: Partial<VehiclePathFacts>): HTMLElement {
  const fixture = TestBed.createComponent(VehiclePathInfo);
  fixture.componentRef.setInput('path', {
    type: 'Universal vehicle path',
    network: 'Vehicle path network 1',
    legacy: false,
    verdicts: [],
    ...path,
  });
  fixture.detectChanges();
  return fixture.nativeElement;
}

describe('VehiclePathInfo', () => {
  it('lists the games verdict and the virtual length per vehicle type', () => {
    const panel = shown({
      verdicts: [{ vehicle: 'Truck', verdict: 'can drive it', virtualLength: '40.00 m' }],
    });

    expect(panel.querySelector('tbody')?.textContent).toContain('40.00 m');
    expect(panel.textContent).not.toContain('neither judged nor measured');
  });

  it('says the game has neither judged nor measured a path without verdicts, instead of an empty table', () => {
    const panel = shown({ legacy: true });

    expect(panel.querySelector('table')).toBeNull();
    expect(panel.textContent).toContain('The game has neither judged nor measured this path');
  });
});
