import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as L from 'leaflet';

import { layerOnTheMap } from './layer-on-the-map';
import { ViewAsked } from './map-view';
import { removeMapWorkingAroundLeafletZoomTimer } from './leaflet-zoom-timer-workaround';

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

function aFamily() {
  const ports = signal<readonly string[]>([]);
  const group = L.layerGroup();
  const layer = TestBed.runInInjectionContext(() =>
    layerOnTheMap({
      add: (map) => group.addTo(map),
      draws: [
        () => {
          group.clearLayers();
          for (const title of ports()) L.marker([0, 0], { title }).addTo(group);
        },
      ],
    }),
  );
  const drawnOn = (map: L.Map) =>
    [...map.getContainer().querySelectorAll('.leaflet-marker-icon')].map((marker) =>
      marker.getAttribute('title'),
    );
  return { layer, ports, drawnOn };
}

const at = (x: number, y: number): ViewAsked => ({
  bounds: L.latLngBounds([[y, x]]),
  margin: 24,
});
const [north, south, risk] = [at(0, 100), at(0, -100), at(50, 50)];

function aFamilyToChooseFrom() {
  const chosen = signal<ViewAsked | null>(null);
  const litRisk = signal<ViewAsked | null>(null);
  const choosingAnArea = signal(false);
  const movedTo: ViewAsked[] = [];
  const layer = TestBed.runInInjectionContext(() =>
    layerOnTheMap({
      draws: [],
      moves: { view: { highlight: (view) => movedTo.push(view) }, litRisk, chosen },
      choosesAnArea: choosingAnArea,
    }),
  );
  const click = (one: ViewAsked) => {
    layer.click(() => chosen.set(one));
    TestBed.tick();
  };
  return { layer, chosen, litRisk, choosingAnArea, movedTo, click };
}

function aFamilyOnAMap() {
  const family = aFamilyToChooseFrom();
  family.layer.attach(mapOnPage());
  TestBed.tick();
  return family;
}

describe('a layer on the map', () => {
  it('draws what was there before the map once the map arrives', () => {
    const { layer, ports, drawnOn } = aFamily();
    ports.set(['North', 'South']);
    TestBed.tick();

    const map = mapOnPage();
    layer.attach(map);
    TestBed.tick();

    expect(drawnOn(map)).toEqual(['North', 'South']);
  });

  it('draws what arrives after the map, and again when it changes', () => {
    const { layer, ports, drawnOn } = aFamily();
    const map = mapOnPage();
    TestBed.tick();
    layer.attach(map);
    TestBed.tick();
    expect(drawnOn(map)).toEqual([]);

    ports.set(['North']);
    TestBed.tick();
    expect(drawnOn(map)).toEqual(['North']);

    ports.set(['South']);
    TestBed.tick();
    expect(drawnOn(map)).toEqual(['South']);
  });

  it('moves the map to what is chosen, and stays when it is let go', () => {
    const { chosen, movedTo } = aFamilyOnAMap();

    chosen.set(north);
    TestBed.tick();
    chosen.set(null);
    TestBed.tick();

    expect(movedTo).toEqual([north]);
  });

  it('moves the map to the lit risk, and stays when it is let go', () => {
    const { litRisk, movedTo } = aFamilyOnAMap();

    litRisk.set(risk);
    TestBed.tick();
    litRisk.set(null);
    TestBed.tick();

    expect(movedTo).toEqual([risk]);
  });

  it('moves the map to a risk that was lit before the map arrived', () => {
    const { layer, litRisk, movedTo } = aFamilyToChooseFrom();
    litRisk.set(risk);
    TestBed.tick();
    expect(movedTo).toEqual([]);

    layer.attach(mapOnPage());
    TestBed.tick();

    expect(movedTo).toEqual([risk]);
  });

  it('moves the map to what is chosen again on a second click, and to another on a click on that', () => {
    const { click, movedTo } = aFamilyOnAMap();

    click(north);
    click(north);
    click(south);

    expect(movedTo).toEqual([north, north, south]);
  });

  it('chooses nothing and stays on a click while an area is being chosen', () => {
    const { chosen, choosingAnArea, click, movedTo } = aFamilyOnAMap();
    click(north);
    choosingAnArea.set(true);

    click(north);
    click(south);

    expect(chosen()).toBe(north);
    expect(movedTo).toEqual([north]);
  });
});
