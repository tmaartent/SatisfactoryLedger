import { ApplicationRef, Component, resource, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Api } from '../../api/api';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { pipeRiskChoice } from './pipe-risk-choice';
import { PipeRisksTab } from './pipe-risks-tab';

const designRisks: DesignRisksResponse = {
  risks: [
    {
      kind: 'pumpWithoutPower',
      piece: 'pump-1',
      pieceClassName: 'Build_PipelinePump_C',
      position: { x: 0, y: 70, z: 0 },
      machines: [],
      unused: false,
      numbers: [{ name: 'pipes only unpowered pumps lift', value: 3, unit: null }],
      placement: null,
    },
  ],
  kinds: [
    {
      kind: 'pumpWithoutPower',
      title: 'A pump without power',
      summary: '',
      source: 'Pipeline Manual, p. 5',
      sourceUrl: 'https://example.test/Pipeline_Manual.pdf',
      order: 'stopsTheFlow',
      count: 1,
      notCheckedBecause: null,
    },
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
  template: `<app-pipe-risks-tab [choice]="choice" [seeIn3d]="seeIn3d()">
    <p class="hint">What the page says first.</p>
  </app-pipe-risks-tab>`,
})
class Host {
  readonly seeIn3d = signal(false);
  readonly choice = pipeRiskChoice({
    snapshot: () => ({ id: 's1' }),
    openTab: () => undefined,
    world: resource({ loader: () => Promise.resolve(world) }),
    buildingName: (className) => className,
  });
}

async function render(
  answer: Promise<unknown> = Promise.resolve({ status: 200, body: designRisks }),
) {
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
  return { element, host: fixture.componentInstance, settle, card };
}

describe('the Pipe design tab, alike on the map and in 3D (BR-A24)', () => {
  it("puts the page's own sentence above the kinds until a risk is picked, then the picked risk's card", async () => {
    const { element, host, settle, card } = await render();
    expect(element.querySelector('.hint')).not.toBeNull();

    host.choice.picked.set(host.choice.listing().listed[0]);
    await settle();

    expect(element.querySelector('.hint')).toBeNull();
    expect(card()?.querySelector('h3')?.textContent).toBe('A pump without power');
    expect(card()?.textContent).toContain('3 pipes only unpowered pumps lift');
  });

  it('offers See in 3D on the card only where the page asks for it, and lets go on Clear', async () => {
    const { host, settle, card } = await render();
    host.choice.picked.set(host.choice.listing().listed[0]);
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

  it('says while the risks are worked out', () => {
    const api = { invoke$Response: vi.fn(() => new Promise(() => undefined)) };
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: Api, useValue: api }],
    });
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'The analysis service is working out the pipe design risks.',
    );
  });

  it('says why the risks could not be worked out', async () => {
    const failure = Promise.reject(new Error('Server error'));
    failure.catch(() => undefined);
    const { element } = await render(failure);

    expect(element.textContent).toContain("The design risks couldn't be worked out:");
  });
});
