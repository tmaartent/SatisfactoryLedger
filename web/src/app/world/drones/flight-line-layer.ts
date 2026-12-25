import * as L from 'leaflet';

import { turnedMark } from '../marks-on-the-map';
import { ListedDrone } from './drone-listing';
import { flightLineColour } from './flight-line';

const Pane = 'flight-lines';
const AboveTheRailsBelowTheTrains = '450';
const TouchWeight = 14;
const ArrowOverItsLine = 0.1;
const Looks = {
  noneChosen: { weight: 1.5, opacity: 0.85 },
  chosen: { weight: 5, opacity: 1 },
  anotherChosen: { weight: 1.5, opacity: 0.5 },
};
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

  draw(drones: readonly ListedDrone[], chosen: ListedDrone | null): void {
    this.lines.clearLayers();
    this.touchTargets.clear();
    if (!this.renderer) return;
    for (const drone of drones) this.drawTouchTarget(drone);
    for (const drone of drones) if (drone !== chosen) this.drawLine(drone, chosen !== null);
    if (chosen && drones.includes(chosen)) this.drawLine(chosen, true, true);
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

  private drawLine({ line }: ListedDrone, oneIsChosen: boolean, chosen = false): void {
    const color = flightLineColour(chosen);
    const look = Looks[chosen ? 'chosen' : oneIsChosen ? 'anotherChosen' : 'noneChosen'];
    const arrow = chosen ? Arrows.coveringTheEndOfAThickLine : Arrows.thin;
    L.polyline(line.points, {
      ...look,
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
      opacity: Math.min(1, look.opacity + ArrowOverItsLine),
      icon: turnedMark({
        shape: `<path d="${arrow.outline}" fill="${color}" stroke="#000" stroke-width="0.4"/>`,
        size: arrow.size,
        towards: line.arrow.towards,
        className: 'flight-line-arrow',
      }),
    }).addTo(this.lines);
  }
}
