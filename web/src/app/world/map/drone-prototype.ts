// PROTOTYPE (#466), throwaway: three variants of how flight lines and drone risks look on the world map, switchable with
// ?variant=A|B|C on /snapshots/:id/map. Real drone ports, made-up pairings. Branch prototype/drone-map only, never merged.
import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import * as L from 'leaflet';

import { AnalysisResponse } from '../../api/models/analysis-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { CatalogNames } from '../../shared/catalog-names';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { Drone, droneWorld, Port, Risk, RiskKind, RiskNames } from './drone-prototype-data';

export type DroneVariant = 'A' | 'B' | 'C';

export const DroneVariants: { key: DroneVariant; name: string }[] = [
  { key: 'A', name: 'Chosen: with risk colours' },
  { key: 'B', name: 'Ports first' },
  { key: 'C', name: 'Risks first' },
];

const LineColour = '#ffffff';
const ChosenColour = '#ffeb3b';
const RiskColours: Record<RiskKind, string> = {
  crowded: '#ff5252',
  noFuel: '#ff9800',
  nothingToLoad: '#ffca28',
  noPairing: '#ce93d8',
};
const BowShare = 0.15;

@Component({
  selector: 'app-drone-prototype',
  imports: [NgTemplateOutlet, SidebarTab, MatButtonModule, MatIconModule],
  templateUrl: './drone-prototype.html',
  styleUrl: './drone-prototype.scss',
})
export class DronePrototype {
  private readonly names = inject(CatalogNames);
  readonly map = input<L.Map>();
  readonly variant = input<DroneVariant>('A');
  readonly world = input<WorldMapResponse>();
  readonly analysis = input<AnalysisResponse>();
  readonly fit = input<(bounds: L.LatLngBounds) => void>();

  protected readonly layerOn = signal(true);
  protected readonly chosenDrone = signal<string | null>(null);
  protected readonly chosenPort = signal<string | null>(null);
  protected readonly unticked = signal<ReadonlySet<RiskKind>>(new Set());
  protected readonly riskNames = RiskNames;
  protected readonly riskColours = RiskColours;
  protected readonly kinds = Object.keys(RiskNames) as RiskKind[];

  protected readonly data = computed(() =>
    droneWorld(this.world(), this.analysis(), (item) => this.names.item(item)),
  );
  protected readonly drones = computed(() =>
    [...this.data().drones].sort((a, b) => b.risks.length - a.risks.length),
  );
  protected readonly ports = computed(() => [...this.data().ports].sort((a, b) => b.load - a.load));

  private readonly layer = L.layerGroup();
  private renderer?: L.SVG;

  constructor() {
    effect((cleanup) => {
      const map = this.map();
      if (!map) return;
      if (!map.getPane('drones')) map.createPane('drones').style.zIndex = '450';
      this.renderer = L.svg({ pane: 'drones', padding: 0.5 });
      this.layer.addTo(map);
      const clear = () => this.clear();
      map.on('click', clear);
      cleanup(() => map.off('click', clear));
    });
    effect(() => {
      this.variant();
      this.clear();
    });
    effect(() => this.draw());
    inject(DestroyRef).onDestroy(() => this.layer.remove());
  }

  protected clear(): void {
    this.chosenDrone.set(null);
    this.chosenPort.set(null);
  }

  protected chooseDrone(drone: Drone): void {
    const next = this.chosenDrone() === drone.id ? null : drone.id;
    this.clear();
    this.chosenDrone.set(next);
    if (next) this.fitTo([drone.home, drone.paired]);
  }

  protected choosePort(port: Port): void {
    const next = this.chosenPort() === port.id ? null : port.id;
    this.clear();
    this.chosenPort.set(next);
    if (next) this.fitTo([port, ...this.at(port).flatMap((d) => [d.home, d.paired])]);
  }

  protected at(port: Port): Drone[] {
    return this.data().drones.filter((d) => d.home === port || d.paired === port);
  }

  protected nameOf(risk: Risk): string {
    return RiskNames[risk.kind];
  }

  protected ofKind(kind: RiskKind): Risk[] {
    return this.data().risks.filter((risk) => risk.kind === kind);
  }

  protected pickRisk(risk: Risk): void {
    if (risk.kind === 'crowded' || risk.kind === 'noPairing') this.choosePort(risk.port);
    else this.chooseDrone(risk.drones[0]);
  }

  protected tick(kind: RiskKind): void {
    const next = new Set(this.unticked());
    if (!next.delete(kind)) next.add(kind);
    this.unticked.set(next);
  }

  protected dockColour(load: number): string {
    return load > 1 ? RiskColours.crowded : load > 0.7 ? '#ffca28' : '#66bb6a';
  }

  protected percent(load: number): string {
    return `${Math.round(load * 100)}%`;
  }

  protected minutes(seconds: number): string {
    const whole = Math.round(seconds);
    return `${Math.floor(whole / 60)}:${String(whole % 60).padStart(2, '0')}`;
  }

  protected kilometres(metres: number): string {
    return `${(metres / 1000).toFixed(1)} km`;
  }

  private fitTo(ports: Port[]): void {
    this.fit()?.(L.latLngBounds(ports.map((port) => port.at)));
  }

  private lit(): ReadonlySet<string> | null {
    const drone = this.chosenDrone();
    if (drone) return new Set([drone]);
    const port = this.chosenPort();
    if (!port) return null;
    return new Set(
      this.data()
        .drones.filter((d) => d.home.id === port || d.paired.id === port)
        .map((d) => d.id),
    );
  }

  private draw(): void {
    const { drones, ports, risks } = this.data();
    const variant = this.variant();
    const lit = this.lit();
    const unticked = this.unticked();
    const chosenPort = this.chosenPort();
    const on = this.layerOn();
    if (!this.map()) return;
    this.layer.clearLayers();
    if (!on) return;

    for (const drone of drones) {
      const chosen = lit?.has(drone.id) ?? false;
      if (variant === 'B' && !chosen) continue;
      const risk =
        variant === 'B'
          ? undefined
          : drone.risks.find((r) => variant === 'A' || !unticked.has(r.kind));
      const colour = risk ? RiskColours[risk.kind] : chosen ? ChosenColour : LineColour;
      const weight = chosen ? 5 : risk ? 2.5 : 1.5;
      const opacity = lit && !chosen ? 0.5 : variant === 'C' && !risk && !chosen ? 0.35 : 0.85;
      this.flightLine(drone, colour, weight, opacity, variant === 'C');
    }

    if (variant === 'B') {
      for (const port of ports) this.dial(port, chosenPort);
      return;
    }
    for (const risk of risks) {
      if (risk.kind !== 'crowded' && risk.kind !== 'noPairing') continue;
      const touched = chosenPort === risk.port.id || risk.drones.some((d) => lit?.has(d.id));
      if (variant === 'C' ? unticked.has(risk.kind) : !touched) continue;
      L.circleMarker(risk.port.at, {
        pane: 'drones',
        renderer: this.renderer,
        radius: 13,
        color: RiskColours[risk.kind],
        weight: 3,
        fillOpacity: 0.15,
      })
        .bindTooltip(`<b>${RiskNames[risk.kind]}</b><br>${risk.text}`)
        .on('click', (event) => {
          L.DomEvent.stopPropagation(event);
          this.choosePort(risk.port);
        })
        .addTo(this.layer);
    }
  }

  private flightLine(
    drone: Drone,
    color: string,
    weight: number,
    opacity: number,
    moving: boolean,
  ): void {
    const [fromY, fromX] = drone.home.at;
    const [toY, toX] = drone.paired.at;
    const dx = toX - fromX;
    const dy = toY - fromY;
    // Latitude grows upwards, so the right of the way is (dy, -dx). The control point lies at twice the bow.
    const controlX = (fromX + toX) / 2 + dy * BowShare * 2;
    const controlY = (fromY + toY) / 2 - dx * BowShare * 2;
    const at = (t: number): [number, number] => [
      (1 - t) ** 2 * fromY + 2 * t * (1 - t) * controlY + t ** 2 * toY,
      (1 - t) ** 2 * fromX + 2 * t * (1 - t) * controlX + t ** 2 * toX,
    ];
    const points = Array.from({ length: 33 }, (_, i) => at(i / 32));
    const says =
      `<b>${drone.name}</b> · ${drone.cargo}<br>${this.kilometres(drone.distance)}, ` +
      `round trip ${this.minutes(drone.roundTrip)}` +
      drone.risks.map((r) => `<br>⚠ ${RiskNames[r.kind]}`).join('');
    const line = { pane: 'drones', renderer: this.renderer, color };
    L.polyline(points, {
      ...line,
      weight,
      opacity,
      className: moving ? 'flight-line-moving' : '',
      dashArray: moving ? '10 6' : undefined,
      interactive: false,
    }).addTo(this.layer);
    L.polyline(points, { ...line, weight: 14, opacity: 0 })
      .bindTooltip(says, { sticky: true })
      .on('click', (event) => {
        L.DomEvent.stopPropagation(event);
        this.chooseDrone(drone);
      })
      .addTo(this.layer);
    const angle = (Math.atan2(-(toY - controlY), toX - controlX) * 180) / Math.PI;
    L.marker(drone.paired.at, {
      pane: 'drones',
      interactive: false,
      opacity: Math.min(1, opacity + 0.1),
      icon: L.divIcon({
        className: '',
        iconSize: [0, 0],
        html:
          `<svg width="32" height="32" viewBox="-16 -16 32 32" style="position:absolute;left:-16px;top:-16px;` +
          `transform:rotate(${angle}deg)"><path d="M-3 0 L-13 -5 L-13 5 Z" fill="${color}" ` +
          `stroke="#000" stroke-width="0.8"/></svg>`,
      }),
    }).addTo(this.layer);
  }

  private dial(port: Port, chosenPort: string | null): void {
    const count = this.at(port).length;
    const faded = chosenPort !== null && chosenPort !== port.id;
    const filled = Math.min(100, port.load * 100);
    L.marker(port.at, {
      pane: 'drones',
      opacity: faded ? 0.55 : 1,
      zIndexOffset: Math.round(port.load * 1000),
      icon: L.divIcon({
        className: '',
        iconSize: [26, 26],
        html:
          `<div style="width:26px;height:26px;border-radius:50%;display:grid;place-items:center;` +
          `background:conic-gradient(${this.dockColour(port.load)} ${filled}%, #37474f 0)">` +
          `<span style="width:18px;height:18px;border-radius:50%;background:#102027;color:#fff;` +
          `font:600 11px/18px sans-serif;text-align:center">${count}</span></div>`,
      }),
    })
      .bindTooltip(
        `<b>${port.name}</b><br>Drones: ${count} · dock ${this.percent(port.load)} busy` +
          port.risks.map((r) => `<br>⚠ ${RiskNames[r.kind]}`).join(''),
      )
      .on('click', (event) => {
        L.DomEvent.stopPropagation(event);
        this.choosePort(port);
      })
      .addTo(this.layer);
  }
}
