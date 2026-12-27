import { Component, computed, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { designRiskListing, PipeRisk, PipeRiskKind, pipeRisksOf } from './design-risk-list';
import { PipeDesignTab } from './pipe-design-tab';

const kind = (
  of: DesignRiskKind,
  order: DesignRiskOrder,
  title: string,
  summary = '',
  source = 'Pipeline Manual, p. 5',
): PipeRiskKind => ({
  kind: of,
  title,
  summary,
  source,
  sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
  order,
  count: 0,
  notCheckedBecause: null,
});

const risk = (
  of: DesignRiskKind,
  piece: string,
  unused = false,
  more: Partial<DesignRiskResponse> = {},
): DesignRiskResponse => ({
  kind: of,
  piece,
  pieceClassName: 'Build_PipelinePump_C',
  position: { x: 0, y: 0, z: 0 },
  machines: [],
  unused,
  numbers: [],
  placement: null,
  ...more,
});

const pumpOne = risk('pumpWithoutPower', 'pump-1', false, {
  machines: [
    { id: 'blender-1', className: 'Build_Blender_C', recipe: null },
    { id: 'blender-2', className: 'Build_Blender_C', recipe: null },
  ],
  numbers: [{ name: 'pipes only unpowered pumps lift', value: 3, unit: null }],
});
const pumpTwo = risk('pumpWithoutPower', 'pump-2', true);
const output = risk('secondaryOutputNotAtTheBottom', 'pipe-1', false, {
  numbers: [{ name: 'above the lowest other source', value: 1.5, unit: 'm' }],
  placement: 'comesLast',
});
const needless = risk('pumpThatLiftsNothing', 'pump-3', false, {
  numbers: [{ name: 'room left without it', value: 8, unit: 'm' }],
});

const report: DesignRisksResponse = {
  risks: [pumpOne, pumpTwo, output, needless],
  kinds: [
    kind(
      'pumpWithoutPower',
      'stopsTheFlow',
      'A pump without power',
      'An unpowered pump lifts nothing.',
      'Pipeline Manual, pp. 5, 7',
    ),
    kind('nearTheLimit', 'canStopAMachineLater', 'Near the limit'),
    kind(
      'secondaryOutputNotAtTheBottom',
      'canStopAMachineLater',
      'A secondary output not at the bottom',
    ),
    {
      ...kind('bufferOnAGasLine', 'worksBadly', 'A fluid buffer on a gas line'),
      notCheckedBecause: "The snapshot doesn't say which fluids are gases.",
    },
    kind('pumpThatLiftsNothing', 'needless', 'A pump that lifts nothing'),
    kind('pumpOnAGasLine', 'needless', 'A pump on a gas line'),
  ],
};

@Component({
  imports: [PipeDesignTab],
  template: `<app-pipe-design-tab
    [kinds]="report.kinds"
    [listing]="listing()"
    [buildingName]="buildingName"
    [partsLinkToPlace]="partsLinkToPlace()"
    [(showUnconnected)]="showUnconnected"
    [(unticked)]="unticked"
    [(picked)]="picked"
  >
    <p class="first">What the page says first.</p>
  </app-pipe-design-tab>`,
})
class Host {
  readonly report = report;
  readonly buildingName = (className: string) => `named ${className}`;
  readonly risks = signal(pipeRisksOf(report.risks));
  readonly partsLinkToPlace = signal(false);
  readonly showUnconnected = signal(false);
  readonly listing = computed(() => designRiskListing(this.risks(), this.showUnconnected()));
  readonly unticked = signal<ReadonlySet<DesignRiskKind>>(new Set());
  readonly picked = signal<PipeRisk | null>(null);

  pipeRisk(piece: string): PipeRisk | undefined {
    return this.risks().find((risk) => risk.piece === piece);
  }
}

async function render() {
  TestBed.configureTestingModule({ providers: [provideRouter([])] });
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const rows = () => [...element.querySelectorAll('details')];
  const heading = (row: Element) =>
    [...row.querySelectorAll('summary > *')]
      .map((part) => part.textContent?.trim())
      .filter(Boolean)
      .join(' ');
  const row = (title: string) =>
    rows().find((found) => found.querySelector('summary strong')?.textContent?.trim() === title)!;
  const settle = () => fixture.whenStable();
  return { fixture, host: fixture.componentInstance, element, rows, heading, row, settle };
}

describe('PipeDesignTab: the design risks by kind, one row per kind (BR-A24, BR-A25)', () => {
  it("puts the page's own first sentence above the list", async () => {
    const { element } = await render();

    expect(element.querySelector('.first')?.textContent).toBe('What the page says first.');
  });

  it("keeps the kinds in the answer's order, whether they found risks, found nothing or weren't checked, and greys out those without risks", async () => {
    const { rows, heading } = await render();

    expect(rows().map(heading)).toEqual([
      'A pump without power · 1',
      'Near the limit · 0',
      'A secondary output not at the bottom · 1',
      'A fluid buffer on a gas line · not checked',
      'A pump that lifts nothing · 1',
      'A pump on a gas line · 0',
    ]);
    expect(rows().map((found) => found.classList.contains('quiet'))).toEqual([
      false,
      true,
      false,
      true,
      false,
      true,
    ]);
  });

  it('gives each kind its own colour, the needless kinds their calmer one', async () => {
    const { row } = await render();

    const dot = (title: string) =>
      row(title).querySelector<HTMLElement>('summary .dot')!.style.backgroundColor;
    expect(dot('A pump that lifts nothing')).toBe('rgb(144, 164, 174)');
    expect(dot('A pump without power')).not.toBe(dot('A pump that lifts nothing'));
  });

  it("opens a kind to the manual's summary and pages, and says why a kind was not checked", async () => {
    const { row } = await render();

    const pump = row('A pump without power').querySelector('.about')?.textContent;
    expect(pump).toContain('An unpowered pump lifts nothing.');
    expect(pump).toContain('Pipeline Manual, pp. 5, 7');
    expect(row('A fluid buffer on a gas line').textContent).toContain(
      "The snapshot doesn't say which fluids are gases.",
    );
  });

  it("names each part's piece and the machines on its network, with its numbers and placement", async () => {
    const { row } = await render();

    const pump = row('A pump without power').querySelector('li')!;
    expect(pump.textContent).toContain('named Build_PipelinePump_C');
    expect(pump.textContent).toContain('named Build_Blender_C ×2');
    expect(pump.textContent).toContain('3 pipes only unpowered pumps lift');
    const part = row('A secondary output not at the bottom').querySelector('li')!;
    expect(part.textContent).toContain('above the lowest other source: 1.5 m');
    expect(part.textContent).toContain('comes last');
    expect(row('A pump that lifts nothing').querySelector('li')?.textContent).toContain(
      'room left without it: 8 m',
    );
  });

  it('unticks a kind and ticks it again, a needless kind like any other', async () => {
    const { host, row, settle } = await render();
    const box = () =>
      row('A pump that lifts nothing').querySelector<HTMLInputElement>('summary input')!;

    box().click();
    await settle();
    expect(host.unticked()).toEqual(new Set(['pumpThatLiftsNothing']));
    expect(box().checked).toBe(false);

    box().click();
    await settle();
    expect(host.unticked()).toEqual(new Set());
  });

  it('has no box to tick on a kind that found nothing', async () => {
    const { row } = await render();

    expect(row('Near the limit').querySelector('summary input')).toBeNull();
  });

  it('picks a part when it is clicked, pressed until another is', async () => {
    const { host, row, settle } = await render();
    const button = () =>
      row('A pump that lifts nothing').querySelector<HTMLButtonElement>('li button')!;

    button().click();
    await settle();

    expect(host.picked()).toBe(host.pipeRisk('pump-3'));
    expect(button().getAttribute('aria-pressed')).toBe('true');
  });

  it('links each part to its place on the map when the page asks for links', async () => {
    const { host, row, settle } = await render();
    host.partsLinkToPlace.set(true);
    await settle();

    expect(row('A pump that lifts nothing').querySelector('li a')?.getAttribute('href')).toContain(
      'focus=pump-3',
    );
    expect(row('A pump that lifts nothing').querySelector('li button')).toBeNull();
  });

  it('opens the kind of a part picked from outside, such as a See in 3D link', async () => {
    const { host, row, settle } = await render();

    host.picked.set(host.pipeRisk('pump-3')!);
    await settle();

    expect(row('A pump that lifts nothing').open).toBe(true);
    expect(row('A pump without power').open).toBe(false);
  });

  it('chooses a linked part when it is clicked, marked as the current one', async () => {
    const { host, row, settle } = await render();
    host.partsLinkToPlace.set(true);
    await settle();
    const link = () => row('A pump that lifts nothing').querySelector<HTMLAnchorElement>('li a')!;

    link().click();
    await settle();

    expect(host.picked()).toBe(host.pipeRisk('pump-3'));
    expect(link().getAttribute('aria-current')).toBe('true');
    expect(row('A pump without power').querySelector('li a')?.hasAttribute('aria-current')).toBe(
      false,
    );
  });

  describe('the parts on unconnected networks', () => {
    const toggle = (element: HTMLElement) =>
      element.querySelector<HTMLInputElement>('.unconnected input');

    it('leaves them out until the toggle, off at first, says how many it hides and shows them marked unconnected', async () => {
      const { host, element, row, heading, settle } = await render();
      expect(heading(row('A pump without power'))).toBe('A pump without power · 1');
      expect(toggle(element)?.checked).toBe(false);
      expect(element.querySelector('.unconnected')?.textContent?.trim()).toBe(
        'Show 1 more on unconnected networks (no machine on them yet)',
      );

      toggle(element)!.click();
      await settle();

      expect(host.showUnconnected()).toBe(true);
      expect(heading(row('A pump without power'))).toBe('A pump without power · 2');
      const parts = [...row('A pump without power').querySelectorAll('li')];
      expect(parts.map((part) => part.textContent?.includes('· unconnected'))).toEqual([
        false,
        true,
      ]);
    });

    it('has no toggle when no part stands on an unconnected network', async () => {
      const { host, element, settle } = await render();
      host.risks.set(pipeRisksOf([pumpOne, output]));
      await settle();

      expect(toggle(element)).toBeNull();
    });
  });

  it('says no design risk stands here when none is listed', async () => {
    const { host, element, settle } = await render();
    host.risks.set(pipeRisksOf([pumpTwo]));
    await settle();

    expect(element.textContent).toContain('No design risks stand here.');
  });
});
