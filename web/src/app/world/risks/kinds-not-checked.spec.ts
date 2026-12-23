import { TestBed } from '@angular/core/testing';

import { KindsNotChecked } from './kinds-not-checked';
import { RiskKind } from './risk-kind';

const kind = (title: string, notCheckedBecause: string | null): RiskKind => ({
  kind: title,
  title,
  summary: '',
  source: '',
  sourceUrl: '',
  order: 'minor',
  count: 0,
  notCheckedBecause,
});

describe('KindsNotChecked', () => {
  const shownFor = (kinds: RiskKind[]): HTMLElement => {
    const fixture = TestBed.createComponent(KindsNotChecked);
    fixture.componentRef.setInput('kinds', kinds);
    fixture.detectChanges();
    return fixture.nativeElement;
  };

  it('names only the kinds that were not checked, or not in full, in one closed line that opens to a line per reason', () => {
    const element = shownFor([
      kind('Wait cycle at intersections', '1 legacy path was skipped.'),
      kind('Station unreachable', null),
      kind("Fuel stop can't keep up", 'Not checked at A: no docks.\nNot checked at B: no route.'),
    ]);

    expect(element.querySelector('details')?.open).toBe(false);
    expect(element.querySelector('summary')?.textContent?.trim()).toBe(
      "Not fully checked: Wait cycle at intersections, Fuel stop can't keep up",
    );
    expect([...element.querySelectorAll('p, li')].map((line) => line.textContent?.trim())).toEqual([
      'Wait cycle at intersections',
      '1 legacy path was skipped.',
      "Fuel stop can't keep up",
      'Not checked at A: no docks.',
      'Not checked at B: no route.',
    ]);
  });

  it('shows nothing when every kind was checked', () => {
    expect(shownFor([kind('Station unreachable', null)]).textContent?.trim()).toBe('');
  });
});
