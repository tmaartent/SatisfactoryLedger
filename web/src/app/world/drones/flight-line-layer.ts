import * as L from 'leaflet';

import { turnedMark } from '../marks-on-the-map';
import { droneColour } from './drone-colours';
import { ListedDrone, PortWithoutAFlight } from './drone-listing';

const Pane = 'flight-lines';
const AboveTheRailsBelowTheTrains = '450';
const TouchWeight = 14;
const ArrowOverItsLine = 0.1;
const Opacities = { noneChosen: 0.85, chosen: 1, anotherChosen: 0.5 };
const Weights = { withoutARisk: 1.5, withARisk: 2.5, chosen: 5 };
const Ring = { radius: 13, weight: 3, fillOpacity: 0.15 };
const Arrows = {
  thin: { size: 32, outline: 'M6.5 8 L1.5 5.5 L1.5 10.5 Z' },
  coveringTheEndOfAThickLine: { size: 48, outline: 'M11 8 L5 4.8 L5 11.2 Z' },
};

export class FlightLineLayer {
  private readonly lines = L.layerGroup();
  private readonly touchTargets = new Map<EventTarget, string>();
  private renderer?: L.Renderer;
  private pressed?: string;

  constructor(private readonly clicked: (drone: string) => void) {}

  attach(map: L.Map): void {
    map.createPane(Pane).style.zIndex = AboveTheRailsBelowTheTrains;
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.lines.addTo(map);
    this.chooseThePressedLineWhereverWebKitPutsTheClick(map);
  }

  draw(drones: readonly ListedDrone[], chosen: ListedDrone | PortWithoutAFlight | null): void {
    this.lines.clearLayers();
    this.touchTargets.clear();
    if (!this.renderer) return;
    for (const drone of drones) this.drawTouchTarget(drone);
    for (const drone of drones) if (drone !== chosen) this.drawLine(drone, chosen !== null);
    if (!chosen) return;
    if ('line' in chosen) this.drawLine(chosen, true, true);
    else this.drawRing(chosen);
  }

  private chooseThePressedLineWhereverWebKitPutsTheClick(map: L.Map): void {
    map
      .getContainer()
      .addEventListener(
        'pointerdown',
        ({ target }) => (this.pressed = target ? this.touchTargets.get(target) : undefined),
        { capture: true },
      );
    map.on('click', () => {
      if (this.pressed !== undefined) this.clicked(this.pressed);
    });
  }

  private drawTouchTarget({ id, line }: ListedDrone): void {
    const target = L.polyline(line.points, {
      pane: Pane,
      renderer: this.renderer,
      weight: TouchWeight,
      opacity: 0,
      className: 'flight-line-touch',
    })
      .addTo(this.lines)
      .getElement();
    if (target) this.touchTargets.set(target, id);
  }

  private drawRing(port: PortWithoutAFlight): void {
    L.circleMarker(port.at, {
      ...Ring,
      color: droneColour(port, true),
      pane: Pane,
      renderer: this.renderer,
      interactive: false,
      className: 'port-without-a-flight',
    }).addTo(this.lines);
  }

  private drawLine(drone: ListedDrone, oneIsChosen: boolean, chosen = false): void {
    const { line, risks } = drone;
    const color = droneColour(drone, chosen);
    const weight = Weights[chosen ? 'chosen' : risks.length > 0 ? 'withARisk' : 'withoutARisk'];
    const opacity = Opacities[chosen ? 'chosen' : oneIsChosen ? 'anotherChosen' : 'noneChosen'];
    const arrow = chosen ? Arrows.coveringTheEndOfAThickLine : Arrows.thin;
    L.polyline(line.points, {
      weight,
      opacity,
      color,
      pane: Pane,
      renderer: this.renderer,
      interactive: false,
      smoothFactor: 0,
      lineCap: 'butt',
      className: `flight-line${chosen ? ' chosen' : ''}`,
    }).addTo(this.lines);
    L.marker(line.arrow.at, {
      pane: Pane,
      interactive: false,
      opacity: Math.min(1, opacity + ArrowOverItsLine),
      icon: turnedMark({
        shape: `<path d="${arrow.outline}" fill="${color}" stroke="#000" stroke-width="0.4"/>`,
        size: arrow.size,
        towards: line.arrow.towards,
        className: 'flight-line-arrow',
      }),
    }).addTo(this.lines);
  }
}
