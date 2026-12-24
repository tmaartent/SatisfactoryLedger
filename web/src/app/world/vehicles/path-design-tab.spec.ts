import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { VehiclePathDesignRiskKind } from '../../api/models/vehicle-path-design-risk-kind';
import { VehiclePathDesignRiskResponse } from '../../api/models/vehicle-path-design-risk-response';
import { VehiclePathDesignRisksResponse } from '../../api/models/vehicle-path-design-risks-response';
import { SeeIn3dLink } from '../area/see-in-3d';
import { DesignRiskDetails } from '../risks/design-listing';
import { PathDesignChoice } from './path-design-choice';
import { PathDesignTab } from './path-design-tab';

const roadEnd: VehiclePathDesignRiskResponse = {
  kind: 'deadEnd',
  sitsAt: 'the end',
  paths: ['there'],
  position: { x: 1250, y: -8, z: 0 },
  numbers: [],
  unused: false,
  station: null,
  way: 'onlyArrive',
};

const report: VehiclePathDesignRisksResponse = {
  risks: [roadEnd],
  kinds: [
    {
      kind: 'deadEnd',
      title: 'Dead end',
      summary: 'Paths only arrive here or only leave.',
      source: 'Truck Test World, B5',
      sourceUrl: 'https://github.com/tmaartent/SatisfactoryLedger/issues/383',
      order: 'stopsVehicles',
      count: 1,
      notCheckedBecause: null,
    },
  ],
  notCheckedBecause: null,
};

function opened() {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const design = {
    showUnused: signal(false),
    unticked: signal<ReadonlySet<VehiclePathDesignRiskKind>>(new Set()),
    shown: signal([roadEnd]),
    picked: signal<VehiclePathDesignRiskResponse | null>(null),
    in3d: signal<SeeIn3dLink | null>({ route: ['/there'], query: { at: 'the end' } }),
    choose: () => undefined,
    report: signal<VehiclePathDesignRisksResponse | undefined>(report),
    failed: signal<string | null>(null),
    details: signal<DesignRiskDetails | null>(null),
  } satisfies PathDesignChoice;
  const fixture = TestBed.createComponent(PathDesignTab);
  fixture.componentRef.setInput('design', design);
  fixture.detectChanges();
  const tab: HTMLElement = fixture.nativeElement;
  const card = () => tab.querySelector('section[aria-label="Chosen vehicle path design risk"]');
  return { tab, fixture, design, card };
}

describe('the Path design tab, alike on the map and in 3D (BR-A29)', () => {
  it('has a box to tick on each kind with risks, and passes on what is unticked', () => {
    const { tab, fixture, design } = opened();
    const box = tab.querySelector<HTMLInputElement>('summary input[type="checkbox"]')!;
    expect(box.getAttribute('aria-label')).toBe('Show Dead end');

    box.click();
    fixture.detectChanges();

    expect(design.unticked()).toEqual(new Set(['deadEnd']));
  });

  it("shows the picked risk's card, with See in 3D only where the page asks for it, and lets go of it on Clear", () => {
    const { fixture, design, card } = opened();
    design.picked.set(roadEnd);
    design.details.set({ order: 'Stops vehicles', title: 'Dead end', summary: '', place: 'here' });
    fixture.detectChanges();
    expect(card()?.querySelector('a')).toBeNull();

    fixture.componentRef.setInput('seeIn3d', true);
    fixture.detectChanges();
    expect(card()?.querySelector('a')?.getAttribute('href')).toBe('/there?at=the%20end');

    card()?.querySelector<HTMLButtonElement>('button')?.click();
    expect(design.picked()).toBeNull();
  });
});
