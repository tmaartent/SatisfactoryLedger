import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { MapVehiclePath } from '../../api/models/map-vehicle-path';
import { removeMapWorkingAroundLeafletZoomTimer } from '../map/leaflet-zoom-timer-workaround';
import { vehiclesOnTheMap } from './vehicles-on-the-map';

const maps: L.Map[] = [];

afterEach(() => {
  for (const map of maps.splice(0)) {
    const container = map.getContainer();
    removeMapWorkingAroundLeafletZoomTimer(map);
    container.remove();
  }
});

function mapOnPage(): L.Map {
  const container = document.createElement('div');
  document.body.append(container);
  const map = L.map(container, { crs: L.CRS.Simple }).setView([0, 0], 0);
  maps.push(map);
  return map;
}

const path = (
  id: string,
  from: number,
  to: number,
  marks: Partial<MapVehiclePath> = {},
): MapVehiclePath => ({
  id,
  type: 'universal',
  vehiclePathNetwork: 0,
  unused: false,
  legacy: false,
  intersection: false,
  verdicts: [
    { vehicle: 'truck', verdict: 'Valid', virtualLengthMetres: Math.abs(to - from) },
    { vehicle: 'tractor', verdict: 'TooSteep', virtualLengthMetres: Math.abs(to - from) + 0.25 },
  ],
  curve: [
    {
      location: { x: from, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
    {
      location: { x: to, y: 0, z: 0 },
      arriveTangent: { x: to - from, y: 0, z: 0 },
      leaveTangent: { x: to - from, y: 0, z: 0 },
    },
  ],
  ...marks,
});

const aRoad = [
  path('there', 0, 50),
  path('back', 50, 0, { intersection: true }),
  path('old', 0, -40, { legacy: true }),
  path('half-built', 100, 140, { unused: true, vehiclePathNetwork: 1 }),
];

function onAMap(paths: MapVehiclePath[] = aRoad) {
  const shapes = signal(paths);
  let infoShown = 0;
  const onTheMap = TestBed.runInInjectionContext(() => vehiclesOnTheMap(shapes, () => infoShown++));
  const map = mapOnPage();
  onTheMap.attach(map);
  TestBed.tick();
  const element = map.getContainer();
  const drawn = (selector: string) =>
    element.querySelectorAll(`.leaflet-vehicle-paths-pane ${selector}`);
  return { onTheMap, map, element, drawn, shapes, infoShown: () => infoShown };
}

const click = (element: Element) =>
  element.dispatchEvent(new MouseEvent('click', { bubbles: true }));

describe('vehiclesOnTheMap: the vehicle path layer of the map', () => {
  it('draws every vehicle path of the snapshot in its own pane', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path')).toHaveLength(4);
  });

  it('draws a path in the neutral colour, a legacy path purple and dashed, an unused one muted and dashed', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path.path')[0].getAttribute('stroke')).toBe('#d7ccc8');
    expect(drawn('path.vehicle-path.legacy')[0].getAttribute('stroke-dasharray')).toBe('6 4');
    expect(drawn('path.vehicle-path.unused')[0].getAttribute('stroke-dasharray')).toBe('4 4');
  });

  it('hatches the paths in an intersection', () => {
    const { drawn } = onAMap();

    expect(drawn('path.vehicle-path.intersection')).toHaveLength(1);
    expect(drawn('path.intersection-hatching')).toHaveLength(1);
  });

  it('marks which way each path runs once zoomed in', () => {
    const { map, drawn } = onAMap();
    expect(drawn('.vehicle-path-way')).toHaveLength(0);

    map.setZoom(1, { animate: false });

    expect(drawn('.vehicle-path-way')).toHaveLength(4);
  });

  it('holds paths only when the snapshot has some, and draws none for a snapshot without them', () => {
    const { onTheMap, drawn } = onAMap([]);

    expect(onTheMap.holdsPaths()).toBe(false);
    expect(drawn('path')).toHaveLength(0);
  });

  it('hides the layer when switched off and draws it again when switched on', () => {
    const { onTheMap, drawn } = onAMap();

    onTheMap.shown.set(false);
    TestBed.tick();
    expect(drawn('path.vehicle-path')).toHaveLength(0);

    onTheMap.shown.set(true);
    TestBed.tick();
    expect(drawn('path.vehicle-path')).toHaveLength(4);
  });

  it('shows a clicked path in the Info panel with its type, network, legacy mark and the games verdicts', () => {
    const { onTheMap, drawn, infoShown } = onAMap();

    click(drawn('path.vehicle-path.legacy')[0]);
    TestBed.tick();

    expect(infoShown()).toBe(1);
    expect(onTheMap.picked()).toEqual({
      id: 'old',
      type: 'Universal vehicle path',
      network: 'Vehicle path network 1 of 2',
      legacy: true,
      verdicts: [
        { vehicle: 'Truck', verdict: 'can drive it', virtualLength: '40.00 m' },
        { vehicle: 'Tractor', verdict: 'too steep', virtualLength: '40.25 m' },
      ],
    });
    expect(drawn('path.picked-vehicle-path')).toHaveLength(1);
  });

  it('lets go of the clicked path on a click elsewhere on the map', () => {
    const { onTheMap, map, drawn } = onAMap();
    click(drawn('path.vehicle-path.path')[0]);
    TestBed.tick();

    map.fire('click', { latlng: L.latLng(500, 500) });
    TestBed.tick();

    expect(onTheMap.picked()).toBeNull();
    expect(drawn('path.picked-vehicle-path')).toHaveLength(0);
  });

  it('lets go of the clicked path when asked', () => {
    const { onTheMap, drawn } = onAMap();
    click(drawn('path.vehicle-path.path')[0]);
    TestBed.tick();

    onTheMap.letGo();

    expect(onTheMap.picked()).toBeNull();
  });
});
