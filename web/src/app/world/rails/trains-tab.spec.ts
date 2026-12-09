import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

import { TrainResponse } from '../../api/models/train-response';
import { UnpredictableLegResponse } from '../../api/models/unpredictable-leg-response';
import { VehicleResponse } from '../../api/models/vehicle-response';
import { trainColour } from './rail-layer';
import { TrainsTab } from './trains-tab';

const locomotive = (id: string, facesBackwards = false): VehicleResponse => ({
  id,
  kind: 'locomotive',
  facesBackwards,
});
const wagon = (id: string): VehicleResponse => ({
  id,
  kind: 'freightWagon',
  facesBackwards: false,
});

const train = (
  id: string,
  name: string,
  vehicles: VehicleResponse[],
  stops: string[],
  twoHeaded = false,
  unpredictableLegs: UnpredictableLegResponse[] = [],
): TrainResponse => ({
  id,
  name,
  length: vehicles.length * 16,
  twoHeaded,
  vehicles,
  stops: stops.map((stop) => ({ station: stop.toLowerCase(), name: stop })),
  legs: [],
  unpredictableLegs,
});

const stop = (name: string) => ({ station: name.toLowerCase(), name });

const coalExpress = train(
  'coal',
  'Coal Express',
  [locomotive('l1'), wagon('w1'), wagon('w2'), locomotive('l2', true)],
  ['Coal Mine', 'Copper Hill', 'Steel Works'],
  true,
  [
    { from: stop('Copper Hill'), to: stop('Steel Works'), why: 'equalRoutes' },
    { from: stop('Steel Works'), to: stop('Coal Mine'), why: 'noWay' },
    { from: stop('Coal Mine'), to: null, why: 'noTrainStation' },
  ],
);
const shunter = train('shunter', 'Shunter', [locomotive('l3')], []);
const shuttle = train('shuttle', 'Shuttle', [locomotive('l4', true), wagon('w3')], ['Coal Mine']);

@Component({
  imports: [TrainsTab],
  template: `<app-trains-tab [trains]="trains" [(chosen)]="chosen" />`,
})
class Host {
  readonly trains = [coalExpress, shunter, shuttle];
  readonly chosen = signal<string | null>(null);
}

async function render() {
  const fixture = TestBed.createComponent(Host);
  await fixture.whenStable();
  const element: HTMLElement = fixture.nativeElement;
  const pills = () => [...element.querySelectorAll<HTMLButtonElement>('[role="radio"]')];
  const pick = async (name: string) => {
    pills()
      .find((pill) => pill.textContent?.trim() === name)!
      .click();
    await fixture.whenStable();
  };
  const text = (selector: string) =>
    element.querySelector(selector)?.textContent?.replace(/\s+/g, ' ').trim();
  return { fixture, host: fixture.componentInstance, element, pills, pick, text };
}

describe('TrainsTab: every train, and the chosen one to scale with its timetable', () => {
  it('lists every train as a pill in its own colour, none chosen at first', async () => {
    const { pills, element } = await render();

    expect(pills().map((pill) => pill.textContent?.trim())).toEqual([
      'Coal Express',
      'Shunter',
      'Shuttle',
    ]);
    expect(pills().map((pill) => pill.style.getPropertyValue('--train'))).toEqual([
      trainColour(0),
      trainColour(1),
      trainColour(2),
    ]);
    expect(pills().every((pill) => pill.getAttribute('aria-checked') === 'false')).toBe(true);
    expect(element.querySelector('.train')).toBeNull();
  });

  it('chooses a train when its pill is clicked, and lets go of it on a second click', async () => {
    const { pick, pills, host } = await render();

    await pick('Shunter');
    expect(host.chosen()).toBe('shunter');
    expect(pills()[1].getAttribute('aria-checked')).toBe('true');

    await pick('Shunter');
    expect(host.chosen()).toBeNull();
  });

  it("shows a chosen train's name, length and two-headedness", async () => {
    const { pick, text } = await render();

    await pick('Coal Express');

    expect(text('.train h3')).toMatch(/^Coal Express · 64 m/);
    expect(text('.train h3 .badge')).toBe('two-headed');
  });

  it('says nothing of two-headedness on a train with a locomotive facing one way', async () => {
    const { pick, element } = await render();

    await pick('Shuttle');

    expect(element.querySelector('.train .badge')).toBeNull();
  });

  it('shows the locomotives and wagons front first, each 16 m to scale, a locomotive facing the way it faces', async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    const vehicles = [...element.querySelectorAll<HTMLElement>('.to-scale .vehicle')];
    expect(vehicles.map((vehicle) => vehicle.textContent?.trim())).toEqual(['L▶', 'F', 'F', '◀L']);
    expect(vehicles.map((vehicle) => vehicle.title)).toEqual([
      'Locomotive, facing forwards',
      'Freight wagon',
      'Freight wagon',
      'Locomotive, facing backwards',
    ]);
    expect(new Set(vehicles.map((vehicle) => vehicle.style.width))).toEqual(new Set(['48px']));
  });

  it("lists a chosen train's timetable stops in order", async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    expect(
      [...element.querySelectorAll('.stops li')].map((stop) => stop.textContent?.trim()),
    ).toEqual(['Coal Mine', 'Copper Hill', 'Steel Works']);
    expect(element.querySelector('.no-route')).toBeNull();
  });

  it('names each leg of the route that is not predicted, and why', async () => {
    const { pick, element } = await render();

    await pick('Coal Express');

    expect(
      [...element.querySelectorAll('.unpredictable li')].map((leg) =>
        leg.textContent?.replace(/\s+/g, ' ').trim(),
      ),
    ).toEqual([
      'Copper Hill → Steel Works not predicted: two routes of equal length',
      'Steel Works → Coal Mine not predicted: no way there',
      'Coal Mine → a stop no longer built not predicted: its train station is gone',
    ]);
  });

  it('names no leg when every leg is predicted', async () => {
    const { pick, element } = await render();

    await pick('Shuttle');

    expect(element.querySelector('.unpredictable')).toBeNull();
  });

  it('says a train without a timetable has no route', async () => {
    const { pick, text } = await render();

    await pick('Shunter');

    expect(text('.no-route')).toBe('No timetable: it has no route.');
  });

  it('says a train whose timetable has a single stop has no route', async () => {
    const { pick, text } = await render();

    await pick('Shuttle');

    expect(text('.no-route')).toBe('One stop, at Coal Mine: it has no route.');
  });
});
