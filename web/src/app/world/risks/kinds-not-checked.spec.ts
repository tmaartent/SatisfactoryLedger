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
  it('names only the kinds that were not checked, or not in full, each with its reason', () => {
    const fixture = TestBed.createComponent(KindsNotChecked);
    fixture.componentRef.setInput('kinds', [
      kind('Wait cycle at intersections', '1 legacy path was skipped.'),
      kind('Station unreachable', null),
      kind("Fuel stop can't keep up", 'The flow analysis failed.'),
    ]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;

    expect([...element.querySelectorAll('p')].map((p) => p.textContent?.trim())).toEqual([
      'Wait cycle at intersections · 1 legacy path was skipped.',
      "Fuel stop can't keep up · The flow analysis failed.",
    ]);
  });
});
