// PROTOTYPE (#385), throwaway: three variants of how vehicle paths, truck stations and vehicles look on the world map,
// switchable with ?variant=A|B|C on /snapshots/:id/map. Draws the made-up example data in truck-prototype-data.ts.
// A: Sibling of the rails. B: One transport set. C: Station view. Branch prototype/truck-map only, never merged.
import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import * as L from 'leaflet';

import { SidebarTab } from '../../sidebar/sidebar-tab';
import {
  Family,
  Intersections,
  PathType,
  PathTypeNames,
  Point,
  RiskKind,
  RiskKinds,
  Risks,
  routeLength,
  segment,
  Segment,
  Segments,
  station,
  stationName,
  Stations,
  toLatLng,
  TruckRisk,
  TruckStation,
  vehicle,
  Vehicle,
  VehicleLengths,
  vehicleNames,
  Vehicles,
} from './truck-prototype-data';

export type TruckVariant = 'A' | 'B' | 'C';

export const TruckVariantNames: Record<TruckVariant, string> = {
  A: 'Sibling of the rails',
  B: 'One transport set',
  C: 'Station view',
};

const PathColour = '#d7ccc8';
const TypeColours: Record<PathType, string> = {
  universal: '#eeeeee',
  truck: '#ff8a65',
  tractor: '#9ccc65',
  explorer: '#4fc3f7',
  'factory cart': '#ba68c8',
};
const LegacyColour = '#9575cd';
const StrandSpacing = 5;

@Component({
  selector: 'app-truck-prototype',
  imports: [NgTemplateOutlet, SidebarTab, MatButtonModule, MatIconModule],
  templateUrl: './truck-prototype.html',
  styleUrl: './truck-prototype.scss',
})
export class TruckPrototype {
  readonly map = input<L.Map>();
  readonly variant = input<TruckVariant>('A');
  readonly fit = input<(bounds: L.LatLngBounds) => void>();
  readonly trainNames = input<string[]>([]);
  readonly railRiskCount = input<number | null>(null);

  protected readonly layerOn = signal(true);
  protected readonly chosenVehicle = signal<string | null>(null);
  protected readonly chosenStation = signal<string | null>(null);
  protected readonly picked = signal<string | null>(null);
  protected readonly unticked = signal<ReadonlySet<RiskKind>>(new Set());
  protected readonly showUnused = signal(false);
  protected readonly trainsOpen = signal(false);

  protected readonly vehicles = Vehicles;
  protected readonly stations = Stations.filter((s) => !s.unused);
  protected readonly unusedStations = Stations.filter((s) => s.unused);
  protected readonly typeColours = TypeColours;
  protected readonly typeNames = Object.entries(PathTypeNames) as [PathType, string][];
  protected readonly legacyColour = LegacyColour;
  protected readonly stationName = stationName;
  protected readonly vehicleNames = vehicleNames;
  protected readonly vehicleLengths = VehicleLengths;
  protected readonly routeLength = routeLength;
  protected readonly kinds = RiskKinds;

  protected readonly chosen = computed(() => {
    const id = this.chosenVehicle();
    return id ? vehicle(id) : null;
  });
  protected readonly chosenStop = computed(() => {
    const id = this.chosenStation();
    return id ? station(id) : null;
  });

  private readonly layer = L.layerGroup();
  private readonly highlightLayer = L.layerGroup();

  constructor() {
    effect(() => {
      const map = this.map();
      if (map && !map.hasLayer(this.layer)) {
        this.layer.addTo(map);
        this.highlightLayer.addTo(map);
      }
    });
    effect(() => this.draw());
    effect(() => this.drawHighlight());
    effect(() => {
      this.variant();
      this.chosenVehicle.set(null);
      this.chosenStation.set(null);
      this.picked.set(null);
      setTimeout(() => this.fitTo(this.networkBounds()));
    });
    inject(DestroyRef).onDestroy(() => {
      this.layer.remove();
      this.highlightLayer.remove();
    });
  }

  // ---- lists ----

  protected risksOfFamily(family: Family): TruckRisk[] {
    return Risks.filter(
      (r) => RiskKinds[r.kind].family === family && (this.showUnused() || !r.unused),
    );
  }

  protected kindsOf(family: Family): RiskKind[] {
    return (Object.keys(RiskKinds) as RiskKind[]).filter(
      (kind) =>
        RiskKinds[kind].family === family &&
        this.risksOfFamily(family).some((r) => r.kind === kind),
    );
  }

  protected risksOfKind(kind: RiskKind): TruckRisk[] {
    return Risks.filter((r) => r.kind === kind && (this.showUnused() || !r.unused));
  }

  protected risksOfVehicle(v: Vehicle): TruckRisk[] {
    return Risks.filter((r) => RiskKinds[r.kind].family === 'vehicle' && r.vehicles.includes(v.id));
  }

  protected risksAtStation(s: TruckStation): TruckRisk[] {
    return Risks.filter((r) => r.station === s.id);
  }

  protected vehiclesAt(s: TruckStation): Vehicle[] {
    return Vehicles.filter((v) => v.stops.includes(s.id));
  }

  protected passingWithoutStopping(s: TruckStation): Vehicle[] {
    return Vehicles.filter(
      (v) => !v.stops.includes(s.id) && v.route.some((id) => this.stationOn(id) === s.id),
    );
  }

  protected fuelOf(v: Vehicle): string {
    for (const s of Stations) {
      const given = s.fuel?.perMinute.find((f) => f.vehicle === v.id);
      if (given) return `${given.rate} ${s.fuel!.item}/min at ${s.name}`;
    }
    return 'refuels nowhere';
  }

  protected fuelTotal(s: TruckStation): number {
    return Math.round((s.fuel?.perMinute.reduce((sum, f) => sum + f.rate, 0) ?? 0) * 10) / 10;
  }

  protected lengthOf(v: Vehicle): number {
    return VehicleLengths[v.kind];
  }

  protected kindOf(risk: TruckRisk) {
    return RiskKinds[risk.kind];
  }

  protected fuelBreakdown(s: TruckStation): string {
    return (s.fuel?.perMinute ?? []).map((f) => `${vehicle(f.vehicle).name} ${f.rate}`).join(', ');
  }

  protected riskNumber(risk: TruckRisk): number {
    return Risks.indexOf(risk) + 1;
  }

  protected kindName(v: Vehicle): string {
    return v.kind[0].toUpperCase() + v.kind.slice(1);
  }

  protected toggleKind(kind: RiskKind): void {
    this.unticked.update((unticked) => {
      const next = new Set(unticked);
      if (!next.delete(kind)) next.add(kind);
      return next;
    });
  }

  protected chooseVehicle(id: string): void {
    this.picked.set(null);
    this.chosenVehicle.set(this.chosenVehicle() === id ? null : id);
    const v = this.chosen();
    if (v && v.route.length > 0) this.fitTo(this.routeBounds(v));
  }

  protected chooseStation(id: string): void {
    this.picked.set(null);
    this.chosenStation.set(this.chosenStation() === id ? null : id);
    const s = this.chosenStop();
    if (s) {
      const [x, y] = s.at;
      this.fitTo(L.latLngBounds([toLatLng([x - 150, y - 150]), toLatLng([x + 150, y + 150])]));
    }
  }

  protected pick(risk: TruckRisk): void {
    this.picked.set(this.picked() === risk.id ? null : risk.id);
    if (this.picked() && risk.at) {
      const points = (risk.segments ?? []).flatMap((id) => segment(id).points);
      const bounds = L.latLngBounds([risk.at, ...points].map(toLatLng));
      this.fitTo(bounds, 1);
    }
  }

  // ---- drawing ----

  private draw(): void {
    const variant = this.variant();
    const on = this.layerOn();
    const chosen = this.chosen();
    const chosenStop = this.chosenStop();
    this.showUnused();
    this.layer.clearLayers();
    if (!on) return;

    const onRoute = new Set(chosen?.route ?? []);
    const throughStop = new Set(
      chosenStop
        ? Vehicles.filter((v) => v.stops.includes(chosenStop.id)).flatMap((v) => v.route)
        : [],
    );

    if (variant === 'A' && chosen) this.drawRouteOutline(chosen);

    for (const s of Segments) {
      const faded =
        (chosen && !onRoute.has(s.id)) || (variant === 'C' && chosenStop && !throughStop.has(s.id));
      this.drawSegment(s, variant, !!faded);
    }
    for (const i of Intersections) {
      L.polyline(i.points.map(toLatLng), {
        color: '#212121',
        weight: 7,
        opacity: chosen ? 0.25 : 0.55,
        dashArray: '2 3',
        lineCap: 'butt',
        interactive: false,
      }).addTo(this.layer);
    }

    if (variant === 'B' && chosen) this.drawRouteCover(chosen);
    if (variant === 'C') this.drawStrands(chosenStop);

    for (const s of Stations) this.drawStation(s, variant, chosen, chosenStop);

    if (variant === 'A') {
      const unticked = this.unticked();
      this.drawRiskDiamonds((r) => RiskKinds[r.kind].family === 'path' && !unticked.has(r.kind));
    }
    if (variant === 'B') this.drawRiskDiamonds(() => true);
    if (variant === 'C') this.drawRiskPins();
  }

  private drawSegment(s: Segment, variant: TruckVariant, faded: boolean): void {
    const colour = s.legacy ? LegacyColour : variant === 'B' ? TypeColours[s.type] : PathColour;
    const opacity = (faded ? 0.35 : 1) * (s.unused ? 0.45 : 1);
    L.polyline(s.points.map(toLatLng), {
      color: colour,
      weight: 3,
      opacity,
      dashArray: s.legacy ? '6 4' : s.unused ? '4 4' : undefined,
    })
      .bindTooltip(this.segmentText(s), { sticky: true })
      .addTo(this.layer);
    if (variant === 'B' && s.invalidFor) {
      L.polyline(s.points.map(toLatLng), {
        color: '#e53935',
        weight: 7,
        opacity: 0.5,
        dashArray: '1 6',
      }).addTo(this.layer);
    }
    if (!s.legacy) this.drawChevrons(s.points, colour, opacity);
  }

  private segmentText(s: Segment): string {
    const parts = [s.legacy ? 'Legacy path (recorded before 1.2)' : PathTypeNames[s.type]];
    if (s.unused) parts.push('no vehicle drives it');
    if (s.invalidFor) parts.push(`not for ${s.invalidFor.kinds.join(', ')}: ${s.invalidFor.why}`);
    const users = Vehicles.filter((v) => v.route.includes(s.id));
    if (users.length > 0) parts.push(`driven by ${users.map((v) => v.name).join(', ')}`);
    return parts.join(' · ');
  }

  private drawChevrons(points: Point[], colour: string, opacity: number): void {
    for (let i = 1; i < points.length; i++) {
      const [x0, y0] = points[i - 1];
      const [x1, y1] = points[i];
      const length = Math.hypot(x1 - x0, y1 - y0);
      const [dx, dy] = [(x1 - x0) / length, (y1 - y0) / length];
      for (let d = 30; d < length - 10; d += 70) {
        const [cx, cy] = [x0 + dx * d, y0 + dy * d];
        const size = 5;
        const tip: Point = [cx + dx * size, cy + dy * size];
        const left: Point = [cx - dx * size - dy * size, cy - dy * size + dx * size];
        const right: Point = [cx - dx * size + dy * size, cy - dy * size - dx * size];
        L.polyline([left, tip, right].map(toLatLng), {
          color: colour,
          weight: 2,
          opacity,
          interactive: false,
        }).addTo(this.layer);
      }
    }
  }

  private routePoints(v: Vehicle): Point[] {
    return v.route.flatMap((id) => segment(id).points);
  }

  private drawRouteOutline(v: Vehicle): void {
    L.polyline(this.routePoints(v).map(toLatLng), {
      color: v.colour,
      weight: 13,
      opacity: 0.9,
      lineJoin: 'round',
      interactive: false,
    }).addTo(this.layer);
  }

  private drawRouteCover(v: Vehicle): void {
    L.polyline(this.routePoints(v).map(toLatLng), {
      color: v.colour,
      weight: 6,
      opacity: 1,
      lineJoin: 'round',
      interactive: false,
    }).addTo(this.layer);
  }

  /** C: every vehicle's route as its own coloured strand beside the path, like lines on a metro map. */
  private drawStrands(chosenStop: TruckStation | null): void {
    const routed = Vehicles.filter((v) => v.route.length > 0);
    routed.forEach((v, index) => {
      const offset = (index - (routed.length - 1) / 2) * StrandSpacing;
      const lit = !chosenStop || v.stops.includes(chosenStop.id);
      for (const id of v.route) {
        L.polyline(offsetLine(segment(id).points, offset).map(toLatLng), {
          color: v.colour,
          weight: 3,
          opacity: lit ? 0.95 : 0.15,
        })
          .bindTooltip(`${v.name} (${v.kind}): ${v.stops.map(stationName).join(' → ')}`, {
            sticky: true,
          })
          .addTo(this.layer);
      }
    });
  }

  private drawStation(
    s: TruckStation,
    variant: TruckVariant,
    chosen: Vehicle | null,
    chosenStop: TruckStation | null,
  ): void {
    const stop = chosen ? chosen.stops.indexOf(s.id) : -1;
    const faded = (chosen && stop < 0) || (chosenStop && chosenStop.id !== s.id) || s.unused;
    const letter = stop >= 0 ? String(stop + 1) : s.mode === 'load' ? 'L' : 'U';
    const fuel = s.fuel ? '<span class="tp-fuel">⛽</span>' : '';
    const icon = L.divIcon({
      className: '',
      html: `<div class="tp-station ${s.form} ${faded ? 'faded' : ''} ${stop >= 0 ? 'stop' : ''}">${letter}${fuel}</div>`,
      iconSize: [22, 22],
      iconAnchor: [11, 11],
    });
    const marker = L.marker(toLatLng(s.at), { icon })
      .bindTooltip(this.stationText(s), { direction: 'top', offset: [0, -10] })
      .addTo(this.layer);
    if (variant === 'C') marker.on('click', () => this.chooseStation(s.id));
  }

  private stationText(s: TruckStation): string {
    const parts = [
      `<strong>${s.name}</strong>`,
      `${s.form === 'fluid' ? 'Fluid' : 'Solid'} truck station, ${s.mode}s`,
    ];
    if (s.holds.length) parts.push(s.holds.join(', '));
    if (s.fuel) parts.push(`fuel: ${this.fuelTotal(s)} ${s.fuel.item}/min`);
    if (s.unused) parts.push('no vehicle stops here');
    return parts.join('<br>');
  }

  private drawRiskDiamonds(shown: (risk: TruckRisk) => boolean): void {
    for (const risk of Risks) {
      if (!risk.at || (risk.unused && !this.showUnused()) || !shown(risk)) continue;
      const kind = RiskKinds[risk.kind];
      const icon = L.divIcon({
        className: '',
        html: `<div class="tp-diamond" style="background:${kind.colour}"></div>`,
        iconSize: [14, 14],
        iconAnchor: [7, 7],
      });
      L.marker(toLatLng(risk.at), { icon })
        .bindTooltip(`${kind.title}: ${risk.numbers}`)
        .on('click', () => this.pick(risk))
        .addTo(this.layer);
    }
  }

  private drawRiskPins(): void {
    const seen = new Map<string, number>();
    for (const risk of Risks) {
      if (!risk.at || (risk.unused && !this.showUnused())) continue;
      const key = risk.at.join(',');
      const nth = seen.get(key) ?? 0;
      seen.set(key, nth + 1);
      const kind = RiskKinds[risk.kind];
      const icon = L.divIcon({
        className: '',
        html: `<div class="tp-pin" style="--risk:${kind.colour}"><span>${this.riskNumber(risk)}</span></div>`,
        iconSize: [22, 28],
        iconAnchor: [-6 - nth * 26, 30],
      });
      L.marker(toLatLng(risk.at), { icon, zIndexOffset: 1000 })
        .bindTooltip(`${this.riskNumber(risk)}. ${kind.title}: ${risk.numbers}`, {
          direction: 'top',
          offset: [0, -28],
        })
        .on('click', () => this.pick(risk))
        .addTo(this.layer);
    }
  }

  private drawHighlight(): void {
    this.highlightLayer.clearLayers();
    const id = this.picked();
    if (!id || !this.layerOn()) return;
    const risk = Risks.find((r) => r.id === id)!;
    const colour = RiskKinds[risk.kind].colour;
    for (const segmentId of risk.segments ?? []) {
      L.polyline(segment(segmentId).points.map(toLatLng), {
        color: colour,
        weight: 10,
        opacity: 0.6,
        interactive: false,
      }).addTo(this.highlightLayer);
    }
    for (const v of risk.heldUp ?? []) {
      L.polyline(this.routePoints(vehicle(v)).map(toLatLng), {
        color: vehicle(v).colour,
        weight: 2,
        opacity: 0.9,
        dashArray: '6 6',
        interactive: false,
      }).addTo(this.highlightLayer);
    }
    if (risk.at) {
      L.marker(toLatLng(risk.at), {
        icon: L.divIcon({
          className: '',
          html: `<div class="tp-ring" style="--risk:${colour}"></div>`,
          iconSize: [40, 40],
        }),
        interactive: false,
      }).addTo(this.highlightLayer);
    }
  }

  // ---- fitting ----

  private networkBounds(): L.LatLngBounds {
    return L.latLngBounds(Segments.flatMap((s) => s.points).map(toLatLng));
  }

  private routeBounds(v: Vehicle): L.LatLngBounds {
    return L.latLngBounds(this.routePoints(v).map(toLatLng));
  }

  private fitTo(bounds: L.LatLngBounds, maxZoom = 0.5): void {
    const fit = this.fit();
    if (fit) fit(bounds);
    else this.map()?.fitBounds(bounds, { padding: [48, 48], maxZoom });
  }

  private stationOn(segmentId: string): string | null {
    const points = segment(segmentId).points;
    return (
      Stations.find((s) => points.some(([x, y]) => x === s.at[0] && y === s.at[1]))?.id ?? null
    );
  }
}

function offsetLine(points: Point[], offset: number): Point[] {
  return points.map(([x, y], i) => {
    const [ax, ay] = points[Math.max(0, i - 1)];
    const [bx, by] = points[Math.min(points.length - 1, i + 1)];
    const length = Math.hypot(bx - ax, by - ay) || 1;
    return [x - ((by - ay) / length) * offset, y + ((bx - ax) / length) * offset];
  });
}
