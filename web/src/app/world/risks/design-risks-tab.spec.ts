import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { DesignReport, DesignRisk, DesignRiskFamily } from './design-listing';
import { DesignRisksTab } from './design-risks-tab';

const family: DesignRiskFamily<DesignRisk, 'stops'> = {
  named: 'path design risks',
  orderTitles: { stops: 'Stops them' },
  colourOf: () => '#e53935',
  noneText: 'None stand here.',
  unusedWord: 'left alone',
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

function open(inputs: { report?: DesignReport<DesignRisk, 'stops'>; failed?: string }) {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(DesignRisksTab<DesignRisk, 'stops'>);
  fixture.componentRef.setInput('family', family);
  fixture.componentRef.setInput('report', inputs.report);
  fixture.componentRef.setInput('failed', inputs.failed ?? null);
  fixture.detectChanges();
  const element: HTMLElement = fixture.nativeElement;
  return { fixture, element };
}

const render = (inputs: Parameters<typeof open>[0]) => open(inputs).element;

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

  it('says a kind that found nothing was not checked when it has a reason, while the others were', () => {
    const report = { ...deadEnds('The snapshot lacks the fact.'), risks: [] };

    expect(render({ report }).querySelector('summary')?.textContent).toContain('· not checked');
  });

  describe('the line above the kinds when no risk is listed', () => {
    const lineOver = (...reasons: (string | null)[]) => {
      const [kind] = deadEnds(null).kinds;
      const kinds = reasons.map((notCheckedBecause, at) => ({
        ...kind,
        kind: `kind ${at}`,
        notCheckedBecause,
      }));
      const element = render({ report: { ...deadEnds(null), kinds, risks: [] } });
      return element.querySelector('.report > p')?.textContent?.trim();
    };
    const lacksTheFact = 'The snapshot lacks the fact.';

    it('says there are none when every kind was checked', () => {
      expect(lineOver(null, null)).toBe('None stand here.');
    });

    it('says nothing was found in the kinds checked, and how many were not', () => {
      expect(lineOver(null, lacksTheFact, lacksTheFact)).toBe(
        "Nothing was found in the kinds that were checked. 2 kinds weren't checked.",
      );
      TestBed.resetTestingModule();
      expect(lineOver(null, null, lacksTheFact)).toBe(
        "Nothing was found in the kinds that were checked. 1 kind wasn't checked.",
      );
    });

    it('says none of the kinds was checked when none was', () => {
      expect(lineOver(lacksTheFact, lacksTheFact)).toBe('None of the kinds was checked.');
    });
  });

  it("marks a risk nothing uses with the family's own word", () => {
    const report = deadEnds(null);
    const { fixture, element } = open({
      report: { ...report, risks: [{ ...report.risks[0], unused: true }] },
    });
    fixture.componentRef.setInput('showUnused', true);
    fixture.detectChanges();

    expect(element.querySelector('li')?.textContent).toContain('· left alone');
  });

  it('opens the kind of a risk picked from outside, and leaves it open once the pick is let go of', () => {
    const report = deadEnds(null);
    const { fixture, element } = open({ report });
    const kind = element.querySelector('details')!;
    expect(kind.open).toBe(false);

    fixture.componentRef.setInput('picked', report.risks[0]);
    fixture.detectChanges();
    expect(kind.open).toBe(true);

    fixture.componentRef.setInput('picked', null);
    fixture.detectChanges();
    expect(kind.open).toBe(true);
  });

  it('links a risk to its place where the page gives one, and keeps it picked on a second click', () => {
    const report = deadEnds(null);
    const { fixture, element } = open({ report });
    fixture.componentRef.setInput('placeLink', (risk: DesignRisk) => ({ focus: risk.sitsAt }));
    fixture.detectChanges();
    const link = () => element.querySelector<HTMLAnchorElement>('li a');

    expect(element.querySelector('li button')).toBeNull();
    expect(link()?.getAttribute('href')).toContain('focus=node%204');
    expect(link()?.hasAttribute('aria-current')).toBe(false);

    for (let click = 0; click < 2; click++) {
      link()!.click();
      fixture.detectChanges();
      expect(fixture.componentInstance.picked()).toBe(report.risks[0]);
      expect(link()?.getAttribute('aria-current')).toBe('true');
    }
  });
});
