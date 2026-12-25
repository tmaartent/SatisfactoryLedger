import * as L from 'leaflet';

import { turnedMark } from '../marks-on-the-map';
import { TouchLines } from '../touch-lines';
import { droneColour } from './drone-colours';
import { ListedDrone, PortWithoutAFlight } from './drone-listing';

const Pane = 'flight-lines';
const AboveTheRailsBelowTheTrains = '450';
const TouchLook = { pane: Pane, weight: 14, className: 'flight-line-touch' };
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
  private readonly touchLines: TouchLines;
  private renderer?: L.Renderer;

  constructor(clicked: (drone: string) => void) {
    this.touchLines = new TouchLines(TouchLook, clicked);
  }

  attach(map: L.Map): void {
    map.createPane(Pane).style.zIndex = AboveTheRailsBelowTheTrains;
    this.renderer = L.svg({ pane: Pane }) ?? undefined;
    this.touchLines.attach(map, this.renderer);
    this.lines.addTo(map);
  }

  draw(drones: readonly ListedDrone[], chosen: ListedDrone | PortWithoutAFlight | null): void {
    this.lines.clearLayers();
    this.touchLines.clear();
    if (!this.renderer) return;
    for (const drone of drones) this.touchLines.draw(drone.id, drone.line.points);
    for (const drone of drones) if (drone !== chosen) this.drawLine(drone, chosen !== null);
    if (!chosen) return;
    if (chosen.kind === 'flight') this.drawLine(chosen, true, true);
    else this.drawRing(chosen);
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
