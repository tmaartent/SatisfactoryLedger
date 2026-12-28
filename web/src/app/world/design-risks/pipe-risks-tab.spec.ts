import { ApplicationRef, Component, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Api } from '../../api/api';
import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskOrder } from '../../api/models/design-risk-order';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { pipeRiskChoice } from './pipe-risk-choice';
import { PipeRisksTab } from './pipe-risks-tab';

const kind = (
  of: DesignRiskKind,
  order: DesignRiskOrder,
  title: string,
  notCheckedBecause: string | null = null,
): DesignRisksResponse['kinds'][number] => ({
  kind: of,
  title,
  summary: `${title}, explained.`,
  source: 'Pipeline Manual, p. 5',
  sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
  order,
  count: 0,
  notCheckedBecause,
});

const risk = (
  of: DesignRiskKind,
  piece: string,
  more: Partial<DesignRiskResponse> = {},
): DesignRiskResponse => ({
  kind: of,
  piece,
  pieceClassName: 'Build_PipelinePump_C',
  position: { x: 0, y: 70, z: 0 },
  machines: [],
  unused: false,
  numbers: [],
  placement: null,
  ...more,
});

const pump = risk('pumpWithoutPower', 'pump-1', {
  machines: [
    { id: 'blender-1', className: 'Build_Blender_C', recipe: null },
    { id: 'blender-2', className: 'Build_Blender_C', recipe: null },
  ],
  numbers: [{ name: 'pipes only unpowered pumps lift', value: 3, unit: null }],
});
const unconnectedPump = risk('pumpWithoutPower', 'pump-2', { unused: true });
const output = risk('secondaryOutputNotAtTheBottom', 'pipe-1', {
  pieceClassName: 'Build_Pipeline_C',
  numbers: [{ name: 'above the lowest other source', value: 1.5, unit: 'm' }],
  placement: 'comesLast',
});

const designRisks: DesignRisksResponse = {
  risks: [pump, unconnectedPump, output],
  kinds: [
    kind('pumpWithoutPower', 'stopsTheFlow', 'A pump without power'),
    kind('nearTheLimit', 'canStopAMachineLater', 'Near the limit'),
    kind(
      'secondaryOutputNotAtTheBottom',
      'canStopAMachineLater',
      'A secondary output not at the bottom',
    ),
    kind(
      'bufferOnAGasLine',
      'worksBadly',
      'A fluid buffer on a gas line',
      "The snapshot doesn't say which fluids are gases.",
    ),
    kind('pumpOnAGasLine', 'needless', 'A pump on a gas line'),
  ],
};

const world: WorldMapResponse = {
  machines: [],
  providers: [],
  consumers: [],
  footprints: [],
  rails: { tracks: [], signals: [], stations: [], bufferStops: [] },
  vehiclePaths: [],
  truckStations: [],
  vehicles: [],
  holdsSavedPlaces: true,
  conveyors: [],
  logistics: [],
};

@Component({
  imports: [PipeRisksTab],
  template: `<app-pipe-risks-tab
    [choice]="choice"
    [partsLinkToPlace]="partsLinkToPlace()"
    [seeIn3d]="seeIn3d()"
  >
    <p class="hint">What the page says first.</p>
  </app-pipe-risks-tab>`,
})
class Host {
  readonly partsLinkToPlace = signal(false);
  readonly seeIn3d = signal(false);
  readonly choice = pipeRiskChoice({
    snapshot: () => ({ id: 's1' }),
    openTab: () => undefined,
    world: resource({ loader: () => Promise.resolve(world) }),
    buildingName: (className) => `named ${className}`,
  });
}

const textOf = (element: Element | null | undefined) =>
  element?.textContent?.replace(/\s+/g, ' ').trim();

async function render(body: DesignRisksResponse = designRisks) {
  return rendered(Promise.resolve({ status: 200, body }));
}

async function rendered(answer: Promise<unknown>) {
  const api = { invoke$Response: vi.fn(() => answer) };
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: Api, useValue: api }],
  });
  const fixture = TestBed.createComponent(Host);
  await TestBed.inject(ApplicationRef).whenStable();
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const settle = () => fixture.whenStable();
  const card = () => element.querySelector('section[aria-label="Chosen pipe design risk"]');
  const row = (title: string) =>
    [...element.querySelectorAll('details')].find(
      (found) => textOf(found.querySelector('summary strong')) === title,
    )!;
  const toggle = () =>
    [...element.querySelectorAll('label')].find((label) =>
      label.textContent?.includes('unconnected'),
    );
  return { element, host: fixture.componentInstance, settle, card, row, toggle };
}

describe('the Pipe design tab, alike on the map and in 3D (BR-A24, BR-A25)', () => {
  it("lists every kind under its order's heading, also one without risks and one not checked", async () => {
    const { element } = await render();

    expect([...element.querySelectorAll('h3, summary')].map(textOf)).toEqual([
      'Stops the flow',
      'A pump without power· 1',
      'Can stop a machine later',
      'Near the limit· 0',
      'A secondary output not at the bottom· 1',
      'Works badly',
      'A fluid buffer on a gas line· not checked',
      'Needless',
      'A pump on a gas line· 0',
    ]);
  });

  it("names each risk's piece, the machines it concerns, its numbers and where a secondary output comes in", async () => {
    const { row } = await render();

    expect(textOf(row('A pump without power').querySelector('li'))).toBe(
      'named Build_PipelinePump_C 3 pipes only unpowered pumps lift named Build_Blender_C ×2',
    );
    expect(textOf(row('A secondary output not at the bottom').querySelector('li'))).toBe(
      'named Build_Pipeline_C: comes last above the lowest other source: 1.5 m no machines',
    );
  });

  it('gives each kind the colour of its markers', async () => {
    const { row } = await render();

    const dot = row('A pump without power').querySelector<HTMLElement>('summary .dot');
    expect(dot?.style.backgroundColor).toBe('rgb(229, 57, 53)');
  });

  it('leaves the risks on unconnected networks out until the toggle, off at first, that says how many it hides', async () => {
    const { host, settle, row, toggle } = await render();
    const box = toggle()?.querySelector('input');
    expect(textOf(toggle())).toBe('Show 1 more on unconnected networks (no machine on them yet)');
    expect(box?.checked).toBe(false);
    expect(row('A pump without power').querySelectorAll('li')).toHaveLength(1);

    box?.click();
    await settle();

    expect(host.choice.showUnused()).toBe(true);
    expect(
      [...row('A pump without power').querySelectorAll('li')].map((listed) =>
        listed.textContent?.includes('· unconnected'),
      ),
    ).toEqual([false, true]);
  });

  it('has no toggle when no risk stands on an unconnected network', async () => {
    const { toggle } = await render({ ...designRisks, risks: [pump, output] });

    expect(toggle()).toBeUndefined();
  });

  it('says no pipe design risk stands here when none is listed and every kind was checked', async () => {
    const kinds = designRisks.kinds.map((kind) => ({ ...kind, notCheckedBecause: null }));
    const { element } = await render({ kinds, risks: [unconnectedPump] });

    expect(element.textContent).toContain('No pipe design risks stand here.');
  });

  it('links each risk to its piece on the map only where the page asks for links', async () => {
    const { host, settle, row } = await render();
    const listed = () => row('A pump without power').querySelector('li')!;
    expect(listed().querySelector('a')).toBeNull();

    host.partsLinkToPlace.set(true);
    await settle();

    expect(listed().querySelector('a')?.getAttribute('href')).toContain('focus=pump-1');
    expect(listed().querySelector('button')).toBeNull();
  });

  it("puts the page's own sentence above the kinds until a risk is picked, then the picked risk's card with its order and summary", async () => {
    const { element, host, settle, card } = await render();
    expect(element.querySelector('.hint')).not.toBeNull();

    host.choice.picked.set(host.choice.shown()[0]);
    await settle();

    expect(element.querySelector('.hint')).toBeNull();
    expect(card()?.querySelector('h3')?.textContent).toBe('A pump without power');
    expect(card()?.textContent).toContain('Stops the flow');
    expect(card()?.textContent).toContain('A pump without power, explained.');
    expect(card()?.textContent).toContain('3 pipes only unpowered pumps lift');
  });

  it('offers See in 3D on the card only where the page asks for it, and lets go on Clear', async () => {
    const { host, settle, card } = await render();
    host.choice.picked.set(host.choice.shown()[0]);
    await settle();
    expect(card()?.querySelector('a')).toBeNull();

    host.seeIn3d.set(true);
    await settle();
    expect(card()?.querySelector('a')?.getAttribute('href')).toContain(
      'pipeDesign=pumpWithoutPower',
    );

    card()?.querySelector<HTMLButtonElement>('button')?.click();
    await settle();
    expect(host.choice.picked()).toBeNull();
  });

  it('says why the risks could not be worked out', async () => {
    const failure = Promise.reject(new Error('Server error'));
    failure.catch(() => undefined);
    const { element } = await rendered(failure);

    expect(element.textContent).toContain("The pipe design risks couldn't be worked out:");
  });
});
