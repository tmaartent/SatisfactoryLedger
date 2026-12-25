import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { DroneResponse } from '../../api/models/drone-response';
import { DronesResponse } from '../../api/models/drones-response';
import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { ViewAsked } from '../map/map-view';
import { dronesOnTheMap } from './drones-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletZoomTimer(map);
    container.remove();
  }
});

const port = (id: string, x: number, y: number) => ({
  id,
  name: id,
  position: { x, y, z: 0 },
});
const [north, south, alone] = [port('North', 0, -100), port('South', 0, 100), port('Alone', 80, 0)];

const drone = (
  home: DroneResponse['home'],
  pairedWith: DroneResponse['pairedWith'],
): DroneResponse => ({ id: `drone of ${home.name}`, home, pairedWith, queueing: null });

const aFleet: DronesResponse = {
  holdsDrones: true,
  drones: [drone(north, south), drone(south, north), drone(alone, null)],
  ports: [north, south, alone],
};

const [ofNorth, ofSouth] = aFleet.drones.map(({ id }) => id);

async function onAMap(answer: DronesResponse = aFleet) {
  const api = { invoke$Response: async () => ({ status: 200, body: answer }) };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const choosingAnArea = signal(false);
  const highlight = vi.fn<(view: ViewAsked) => void>();
  const droneClicked = vi.fn();
  const drones = TestBed.runInInjectionContext(() =>
    dronesOnTheMap(() => ({ id: 's1' }), { highlight }, droneClicked, choosingAnArea),
  );
  const container = document.createElement('div');
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 0], 0);
  maps.push(map);
  drones.attach(map);
  await TestBed.inject(ApplicationRef).whenStable();
  const drawn = (selector: string) => [...container.querySelectorAll(selector)];
  const look = (selector: string) =>
    drawn(selector).map((line) =>
      ['stroke', 'stroke-width', 'stroke-opacity', 'stroke-dasharray'].map((name) =>
        line.getAttribute(name),
      ),
    );
  const press = (index: number) =>
    drawn('path.flight-line-touch')[index].dispatchEvent(
      new MouseEvent('pointerdown', { bubbles: true }),
    );
  const clickLine = (index: number) => {
    press(index);
    drawn('path.flight-line-touch')[index].dispatchEvent(
      new MouseEvent('click', { bubbles: true }),
    );
    TestBed.tick();
  };
  const clickBesideTheLines = () => {
    container.dispatchEvent(new MouseEvent('click', { bubbles: true }));
    TestBed.tick();
  };
  const pressBesideTheLines = () =>
    container.dispatchEvent(new MouseEvent('pointerdown', { bubbles: true }));
  return {
    drones,
    drawn,
    look,
    press,
    clickLine,
    pressBesideTheLines,
    clickBesideTheLines,
    choosingAnArea,
    highlight,
    droneClicked,
  };
}

const everyMark = '.leaflet-flight-lines-pane :is(path, .flight-line-arrow)';

const thinAndWhite = ['#ffffff', '1.5', '0.85', null];

describe('dronesOnTheMap', () => {
  it('draws a thin, solid, white line with an arrow per flight, and none for a port without one', async () => {
    const { drones, drawn, look } = await onAMap();

    expect(look('path.flight-line')).toEqual([thinAndWhite, thinAndWhite]);
    expect(drawn('.flight-line-arrow')).toHaveLength(2);
    expect(drones.offersToggle()).toBe(true);
  });

  it.each([
    ['from before drones were read', { holdsDrones: false, drones: [], ports: [] }],
    ['in which no drone flies', { ...aFleet, drones: [drone(alone, null)] }],
  ])('draws no line and offers no button for a snapshot %s', async (_, answer) => {
    const { drones, drawn } = await onAMap(answer);

    expect(drawn(everyMark)).toHaveLength(0);
    expect(drones.offersToggle()).toBe(false);
  });

  it('hides the lines and their arrows when switched off and draws them again when switched on', async () => {
    const { drones, drawn } = await onAMap();

    drones.shown.set(false);
    TestBed.tick();
    expect(drawn(everyMark)).toHaveLength(0);

    drones.shown.set(true);
    TestBed.tick();
    expect(drawn('path.flight-line')).toHaveLength(2);
  });

  it('makes the chosen line thick and yellow, on top and in view, and puts the others at half strength', async () => {
    const { drones, look, highlight } = await onAMap();

    drones.choice.chosen.set(ofNorth);
    TestBed.tick();

    expect(look('path.flight-line')).toEqual([
      ['#ffffff', '1.5', '0.5', null],
      ['#ffeb3b', '5', '1', null],
    ]);
    const { bounds } = highlight.mock.calls[0][0];
    expect(
      bounds.contains([
        [100, 0],
        [-100, 0],
      ]),
    ).toBe(true);
    expect([bounds.contains([0, -29]), bounds.contains([0, 29])]).toEqual([true, false]);

    drones.choice.chosen.set(null);
    TestBed.tick();

    expect(look('path.flight-line')).toEqual([thinAndWhite, thinAndWhite]);
    expect(highlight).toHaveBeenCalledOnce();
  });

  it('chooses the drone of a clicked line, asks to show its row, and moves to it again on a second click', async () => {
    const { drones, clickLine, highlight, droneClicked } = await onAMap();

    clickLine(1);
    clickLine(1);

    expect(drones.choice.chosen()).toBe(ofSouth);
    expect(drones.choice.asksToShowTheRow()).toBe(true);
    expect(droneClicked).toHaveBeenCalledTimes(2);
    expect(highlight).toHaveBeenCalledTimes(2);
  });

  it('chooses the pressed line though the browser puts the click beside it, and nothing for a press beside the lines', async () => {
    const { drones, press, pressBesideTheLines, clickBesideTheLines, droneClicked } =
      await onAMap();

    press(1);
    clickBesideTheLines();
    expect(drones.choice.chosen()).toBe(ofSouth);

    pressBesideTheLines();
    clickBesideTheLines();
    expect(droneClicked).toHaveBeenCalledOnce();
  });

  it('leaves a line alone while an area is being chosen', async () => {
    const { drones, clickLine, choosingAnArea, droneClicked } = await onAMap();
    choosingAnArea.set(true);

    clickLine(0);

    expect(drones.choice.chosen()).toBeNull();
    expect(droneClicked).not.toHaveBeenCalled();
  });
});
