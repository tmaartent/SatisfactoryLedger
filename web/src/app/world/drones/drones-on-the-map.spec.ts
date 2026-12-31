import { ApplicationRef, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { Strength } from '../map/layers-by-tab';
import { Api } from '../../api/api';
import { DroneResponse } from '../../api/models/drone-response';
import { DronesResponse } from '../../api/models/drones-response';
import { removeMapWorkingAroundLeafletAnimations } from '../map/leaflet-animations-workaround';
import { ViewAsked } from '../map/map-view';
import { DroneChoice, DronesOnTheMap, dronesOnTheMap } from './drones-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletAnimations(map);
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
  riskIndexes: number[] = [],
): DroneResponse => ({
  id: `drone of ${home.name}`,
  home,
  pairedWith,
  queueing: null,
  riskIndexes,
});

const aFleet: DronesResponse = {
  holdsDrones: true,
  drones: [drone(north, south), drone(south, north), drone(alone, null)],
  ports: [],
  risks: [],
  riskKinds: [],
  risksNotCheckedBecause: null,
};

const withRisks: DronesResponse = {
  ...aFleet,
  drones: [drone(north, south, [0]), drone(south, north), drone(alone, null)],
  ports: [
    {
      ...alone,
      pairedWith: null,
      flatDistanceMetres: null,
      canRefuel: true,
      basedIndexes: [2],
      flyingInIndexes: [],
      queueingIndexes: [],
      riskIndexes: [1],
    },
  ],
  risks: [
    { kind: 'portWithoutPower', port: north, numbers: [] },
    { kind: 'droneWithoutPairing', port: alone, numbers: [] },
  ],
};

const [ofNorth, ofSouth] = aFleet.drones.map(({ id }) => id);

async function onAMap(answer: DronesResponse = aFleet) {
  const api = { invoke$Response: async () => ({ status: 200, body: answer }) };
  TestBed.configureTestingModule({ providers: [{ provide: Api, useValue: api }] });
  const openTab = signal('drones');
  const highlight = vi.fn<(view: ViewAsked) => void>();
  const droneClicked = vi.fn();
  const strengthOnTheTab = signal<Strength>('shown');
  const drones: DronesOnTheMap = TestBed.runInInjectionContext(() =>
    dronesOnTheMap(
      () => ({ id: 's1' }),
      openTab,
      { highlight },
      () => (drones.switchedOn() ? strengthOnTheTab() : 'hidden'),
      droneClicked,
    ),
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
    highlight,
    droneClicked,
    strengthOnTheTab,
    pane: () => container.querySelector<HTMLElement>('.leaflet-flight-lines-pane'),
  };
}

const everyMark = '.leaflet-flight-lines-pane :is(path, .flight-line-arrow)';

const [ofNorthsDrone, ofSouthsDrone] = ['#26c6da', '#ffca28'];
const unchosen = [ofNorthsDrone, ofSouthsDrone].map((colour) => [colour, '2.5', '0.85', null]);

describe('dronesOnTheMap', () => {
  it('draws a solid line with an arrow per flight, in the colour of its drone, and none for a port without one', async () => {
    const { drones, drawn, look } = await onAMap();

    expect(look('path.flight-line')).toEqual(unchosen);
    expect(drawn('.flight-line-arrow')).toHaveLength(2);
    expect(drones.offersToggle()).toBe(true);
  });

  it.each([
    ['from before drones were read', { ...aFleet, holdsDrones: false, drones: [] }],
    ['in which no drone flies', { ...aFleet, drones: [drone(alone, null)] }],
  ])('draws no line and offers no button for a snapshot %s', async (_, answer) => {
    const { drones, drawn } = await onAMap(answer);

    expect(drawn(everyMark)).toHaveLength(0);
    expect(drones.offersToggle()).toBe(false);
  });

  it('fades the lines where the open tab fades them, and draws none where it hides them', async () => {
    const { drawn, pane, strengthOnTheTab } = await onAMap();

    strengthOnTheTab.set('faded');
    TestBed.tick();
    expect([pane()?.style.opacity, drawn('path.flight-line').length]).toEqual(['0.15', 2]);

    strengthOnTheTab.set('hidden');
    TestBed.tick();
    expect(drawn(everyMark)).toHaveLength(0);
  });

  it('hides the lines and their arrows when switched off and draws them again when switched on', async () => {
    const { drones, drawn } = await onAMap();

    drones.switchedOn.set(false);
    TestBed.tick();
    expect(drawn(everyMark)).toHaveLength(0);

    drones.switchedOn.set(true);
    TestBed.tick();
    expect(drawn('path.flight-line')).toHaveLength(2);
  });

  it('makes the chosen line thick in its own colour, on top and in view, and puts the others at half strength', async () => {
    const { drones, look, highlight } = await onAMap();

    drones.choice.chosen.set(ofNorth);
    TestBed.tick();

    expect(look('path.flight-line')).toEqual([
      [ofSouthsDrone, '2.5', '0.5', null],
      [ofNorthsDrone, '5', '1', null],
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

    expect(look('path.flight-line')).toEqual(unchosen);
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

  describe('BR-A31: the drone risks', () => {
    const pick = (choice: DroneChoice, row: string) => {
      const listing = choice.listing();
      if (listing.state !== 'ready') throw new Error(listing.state);
      choice.pickedRisk.set(listing.rows.find(({ id }) => id === row)!.risks[0]);
      TestBed.tick();
    };

    it("draws the line of a drone with a risk in the drone's own colour, chosen or not", async () => {
      const { drones, look, drawn } = await onAMap(withRisks);
      expect(look('path.flight-line')).toEqual(unchosen);
      expect(drawn('.port-without-a-flight')).toHaveLength(0);

      drones.choice.chosen.set(ofNorth);
      TestBed.tick();

      expect(look('path.flight-line.chosen')).toEqual([[ofNorthsDrone, '5', '1', null]]);
    });

    it('moves to the port a risk of the chosen drone is about, and stays when the risk is let go', async () => {
      const { drones, highlight, look } = await onAMap(withRisks);
      drones.choice.chosen.set(ofNorth);
      TestBed.tick();

      pick(drones.choice, ofNorth);
      expect(highlight).toHaveBeenCalledTimes(2);
      const { bounds } = highlight.mock.calls[1][0];
      expect([bounds.getSouthWest(), bounds.getNorthEast()]).toEqual([
        { lat: 100, lng: 0 },
        { lat: 100, lng: 0 },
      ]);
      expect(look('path.flight-line.chosen')).toHaveLength(1);

      drones.choice.pickedRisk.set(null);
      TestBed.tick();
      expect(highlight).toHaveBeenCalledTimes(2);
    });

    it('switches the flight lines on again for a picked risk', async () => {
      const { drones, drawn } = await onAMap(withRisks);
      drones.choice.chosen.set(ofNorth);
      drones.switchedOn.set(false);
      TestBed.tick();

      pick(drones.choice, ofNorth);

      expect(drones.switchedOn()).toBe(true);
      expect(drawn('path.flight-line')).toHaveLength(2);
    });

    it('marks a chosen port without a flight with a ring in its own colour, moves to it for its risk too, and takes the ring away with the lines', async () => {
      const { drones, highlight, look, drawn } = await onAMap(withRisks);

      drones.choice.chosen.set(alone.id);
      TestBed.tick();
      pick(drones.choice, alone.id);

      expect(look('.port-without-a-flight')).toEqual([['#f06292', '3', '1', null]]);
      expect(highlight.mock.calls.map(([{ bounds }]) => bounds.getCenter())).toEqual([
        { lat: -0, lng: 80 },
        { lat: -0, lng: 80 },
      ]);

      drones.switchedOn.set(false);
      TestBed.tick();
      expect(drawn('.port-without-a-flight')).toHaveLength(0);

      drones.switchedOn.set(true);
      drones.choice.chosen.set(null);
      TestBed.tick();
      expect(drawn('.port-without-a-flight')).toHaveLength(0);
    });
  });
});
