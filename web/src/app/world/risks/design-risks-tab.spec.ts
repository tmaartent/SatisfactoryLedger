import { TestBed } from '@angular/core/testing';

import { DesignReport, DesignRisk, DesignRiskFamily } from './design-listing';
import { DesignRisksTab } from './design-risks-tab';

const family: DesignRiskFamily<DesignRisk, 'stops'> = {
  named: 'path design risks',
  orderTitles: { stops: 'Stops them' },
  colours: { deadEnd: '#e53935' },
  noneText: 'None stand here.',
  unusedText: (count) => `${count} more`,
  placeOf: (risk) => risk.sitsAt,
  concernsOf: () => null,
};
const deadEnds = (notCheckedBecause: string | null): DesignReport<DesignRisk, 'stops'> => ({
  kinds: [
    {
      kind: 'deadEnd',
      title: 'Dead end',
      summary: 'It ends.',
      source: 'Wiki',
      sourceUrl: 'https://example.test',
      order: 'stops',
      count: 1,
      notCheckedBecause,
    },
  ],
  risks: [{ kind: 'deadEnd', sitsAt: 'node 4', unused: false, numbers: [] }],
  notCheckedBecause: null,
});

function render(inputs: { report?: DesignReport<DesignRisk, 'stops'>; failed?: string }) {
  const fixture = TestBed.createComponent(DesignRisksTab<DesignRisk, 'stops'>);
  fixture.componentRef.setInput('family', family);
  fixture.componentRef.setInput('report', inputs.report);
  fixture.componentRef.setInput('failed', inputs.failed ?? null);
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  return element;
}

describe('DesignRisksTab', () => {
  it('says the design risks are being worked out until there is a report', () => {
    const element = render({});

    expect(element.querySelector('mat-progress-bar')).not.toBeNull();
    expect(element.textContent).toContain(
      'The analysis service is working out the path design risks.',
    );
  });

  it("says why the design risks couldn't be worked out", () => {
    expect(render({ failed: 'A path looped into itself' }).textContent?.trim()).toBe(
      "The path design risks couldn't be worked out: A path looped into itself",
    );
  });

  it('says why a kind was not checked in full, beside the risks it found', () => {
    const kind = render({ report: deadEnds('1 legacy path was skipped.') }).querySelector(
      'details',
    );

    expect(kind?.querySelector('summary')?.textContent).toContain('· 1');
    expect(kind?.textContent).toContain('1 legacy path was skipped.');
  });
});
