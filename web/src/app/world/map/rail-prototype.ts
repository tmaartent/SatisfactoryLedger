// PROTOTYPE (#265), throwaway: three variants of how rails, signals and trains look on the world map, switchable
// with ?variant=A|B|C on /snapshots/:id/map. Draws the made-up example data in rail-prototype-data.ts.
// A: Layer view. B: Block view. C: Train view. Lives on the branch prototype/rail-map only, never merged.
import { Component, computed, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import * as L from 'leaflet';

import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import {
  blockLength,
  Blocks,
  blocksAlong,
  BufferStops,
  DeadEnds,
  Point,
  RailRisk,
  RailRiskKind,
  RailRisks,
  RiskKinds,
  Signals,
  Signal,
  stationName,
  Switches,
  Track,
  Tracks,
  Train,
  trainLength,
  Trains,
  TrainStations,
  toLatLng,
  twoHeaded,
  Vehicle,
  VehicleLength,
} from './rail-prototype-data';
import { coveredBySidebar } from './visible-part';

export type RailVariant = 'A' | 'B' | 'C';

export const RailVariantNames: Record<RailVariant, string> = {
  A: 'Layer view',
  B: 'Block view',
  C: 'Train view',
};

const BlockColours: Record<string, string> = {
  b1: '#42a5f5',
  b2: '#66bb6a',
  b3: '#ffa726',
  b4: '#ec407a',
  b5: '#26c6da',
  b6: '#ab47bc',
  b7: '#ffee58',
  b8: '#8d6e63',
};

const PlatformColours = { freight: '#a1887f', fluid: '#29b6f6', empty: '#9e9e9e' };

@Component({
  selector: 'app-rail-prototype',
  imports: [SidebarTab, MatButtonModule, MatIconModule],
  templateUrl: './rail-prototype.html',
  styleUrl: './rail-prototype.scss',
})
export class RailPrototype {
  readonly map = input<L.Map>();
  readonly variant = input<RailVariant>('A');

  private readonly sidebar = inject(SidebarTabs);
  protected readonly layerOn = signal(true);
  protected readonly pickedTrain = signal<string>('coal-express');
  protected readonly unticked = signal<ReadonlySet<RailRiskKind>>(new Set());
  private readonly openTab = computed(() => this.sidebar.current()?.key);

  protected readonly trains = Trains;
  protected readonly blocks = Blocks;
  protected readonly risks = RailRisks;
  protected readonly kinds = Object.entries(RiskKinds) as [
    RailRiskKind,
    (typeof RiskKinds)[RailRiskKind],
  ][];
  protected readonly stationName = stationName;
  protected readonly trainLength = trainLength;
  protected readonly twoHeaded = twoHeaded;
  protected readonly blockColours = BlockColours;
  protected readonly vehicleLength = VehicleLength;
  protected readonly selected = computed(() => Trains.find((t) => t.id === this.pickedTrain())!);
  /** For C: how many blocks the strip shows at once; small here, since the example routes are short. */
  protected readonly stripSize = 5;
  /** For C: the block the strip is centred on, set by clicking the route; null is the default focus. */
  private readonly clickedBlock = signal<{ train: string; index: number } | null>(null);
  protected readonly stripFocus = computed(() => {
    const train = this.selected();
    const clicked = this.clickedBlock();
    if (clicked?.train === train.id) return { index: clicked.index, why: 'where you clicked' };
    const along = blocksAlong(train);
    const first = this.risksOfTrain(train)
      .map((risk) => ({
        risk,
        index: along.findIndex((entry) =>
          risk.tracks.some((id) => Tracks.find((t) => t.id === id)?.block === entry.block.id),
        ),
      }))
      .filter((at) => at.index >= 0)
      .sort((a, b) => a.index - b.index)[0];
    if (first) return { index: first.index, why: `its first design risk: ${this.riskTitle(first.risk)}` };
    return { index: 0, why: 'the start of the route' };
  });

  private readonly layer = L.layerGroup();
  private readonly popups = new Map<string, L.Marker>();

  constructor() {
    effect(() => {
      const map = this.map();
      if (map && !map.hasLayer(this.layer)) this.layer.addTo(map);
    });
    effect(() => this.draw());
    effect(() => {
      this.variant();
      const map = this.map();
      if (map) setTimeout(() => this.fit(map));
    });
    inject(DestroyRef).onDestroy(() => this.layer.remove());
  }

  protected riskTitle(risk: RailRisk): string {
    return RiskKinds[risk.kind].title;
  }

  protected riskColour(risk: RailRisk): string {
    return RiskKinds[risk.kind].colour;
  }

  protected risksOf(kind: RailRiskKind): RailRisk[] {
    return RailRisks.filter((risk) => risk.kind === kind);
  }

  protected toggleKind(kind: RailRiskKind): void {
    this.unticked.update((unticked) => {
      const next = new Set(unticked);
      if (!next.delete(kind)) next.add(kind);
      return next;
    });
  }

  protected focusRisk(risk: RailRisk): void {
    const map = this.map();
    if (!map) return;
    map.setView(toLatLng(risk.at), 1.5);
    setTimeout(() => this.popups.get(risk.id)?.openPopup(), 300);
  }

  protected vehicleText(vehicle: Vehicle): string {
    switch (vehicle) {
      case 'locomotive':
        return 'Loco ▶';
      case 'locomotive (backwards)':
        return '◀ Loco';
      case 'freight wagon':
        return 'Freight';
      case 'fluid wagon':
        return 'Fluid';
    }
  }

  protected vehicleShort(vehicle: Vehicle): string {
    return {
      locomotive: 'L▶',
      'locomotive (backwards)': '◀L',
      'freight wagon': 'F',
      'fluid wagon': 'Fl',
    }[vehicle];
  }

  protected blockName(id: string): string {
    return Blocks.find((block) => block.id === id)?.name ?? id;
  }

  protected blockLength(id: string): number {
    return Math.round(blockLength(id));
  }

  protected signalsInto(id: string): string {
    const into = Signals.filter((s) => s.into === id);
    const block = into.filter((s) => s.kind === 'block').length;
    const path = into.filter((s) => s.kind === 'path').length;
    return (
      [block ? `${block} block` : '', path ? `${path} path` : ''].filter(Boolean).join(', ') ||
      'none'
    );
  }

  protected risksOfTrain(train: Train): RailRisk[] {
    return RailRisks.filter(
      (risk) =>
        risk.train === train.id ||
        (!risk.train && risk.tracks.some((track) => train.route.includes(track))),
    );
  }

  /** For C: a window of the blocks along the route, centred on the focus, with what the train's length does after each path block. */
  protected routeStrip(train: Train): {
    shown: {
      name: string;
      length: number;
      path: boolean;
      colour: string;
      tooShort: boolean;
      focus: boolean;
      number: number;
    }[];
    first: number;
    last: number;
    total: number;
  } {
    const along = blocksAlong(train);
    const length = trainLength(train);
    const focus = Math.min(this.stripFocus().index, along.length - 1);
    const first = Math.max(0, Math.min(focus - Math.floor(this.stripSize / 2), along.length - this.stripSize));
    const last = Math.min(along.length, first + this.stripSize);
    return {
      shown: along.slice(first, last).map((entry, j) => {
        const i = first + j;
        return {
          name: entry.block.name,
          length: Math.round(entry.length),
          path: entry.block.path,
          colour: BlockColours[entry.block.id],
          tooShort: i > 0 && along[i - 1].block.path && entry.length < length,
          focus: i === focus,
          number: i + 1,
        };
      }),
      first: first + 1,
      last,
      total: along.length,
    };
  }

  private focusTrack(train: Train, trackId: string): void {
    const block = Tracks.find((t) => t.id === trackId)!.block;
    const index = blocksAlong(train).findIndex((entry) => entry.block.id === block);
    if (index >= 0) this.clickedBlock.set({ train: train.id, index });
  }

  protected readonly riskNumber = (risk: RailRisk) => RailRisks.indexOf(risk) + 1;

  private fit(map: L.Map): void {
    const points =
      this.variant() === 'C'
        ? this.selected()
            .route.flatMap((id) => Tracks.find((t) => t.id === id)!.points)
            .map(toLatLng)
        : Tracks.flatMap((t) => t.points).map(toLatLng);
    const covered = coveredBySidebar(map.getContainer().getBoundingClientRect());
    map.fitBounds(L.latLngBounds(points), {
      paddingTopLeft: [24 + covered.left, 24 + covered.top],
      paddingBottomRight: [24 + covered.right, 24 + covered.bottom],
    });
  }

  private draw(): void {
    const variant = this.variant();
    const on = this.layerOn();
    const tab = this.openTab();
    const unticked = this.unticked();
    const train = this.selected();
    this.layer.clearLayers();
    this.popups.clear();
    if (!on) return;
    if (variant === 'A') this.drawLayerView(tab === 'rail-design', unticked);
    if (variant === 'B') this.drawBlockView();
    if (variant === 'C') this.drawTrainView(train);
  }

  // --- A: Layer view ---------------------------------------------------------------------------------------------

  private drawLayerView(showRisks: boolean, unticked: ReadonlySet<RailRiskKind>): void {
    for (const track of Tracks) {
      this.trackLine(track, { color: '#263238', weight: 6, opacity: 0.9 });
      this.trackLine(track, { color: '#cfd8dc', weight: 2.5 }).bindTooltip(this.trackTip(track));
    }
    this.drawSwitches('#ffffff');
    this.drawStations(true);
    this.drawBufferStops();
    for (const s of Signals) this.signal(s, 1);
    if (!showRisks) return;
    for (const risk of RailRisks.filter((r) => !unticked.has(r.kind))) {
      const { colour, title } = RiskKinds[risk.kind];
      const marker = L.marker(toLatLng(risk.at), {
        icon: L.divIcon({
          html: `<span style="background-color: ${colour}"></span>`,
          className: 'design-risk',
          iconSize: [12, 12],
          iconAnchor: [6, 20],
        }),
        title,
      })
        .bindPopup(this.riskPopup(risk))
        .addTo(this.layer);
      this.popups.set(risk.id, marker);
    }
  }

  // --- B: Block view ---------------------------------------------------------------------------------------------

  private drawBlockView(): void {
    for (const risk of RailRisks)
      for (const id of risk.tracks)
        this.trackLine(
          Tracks.find((t) => t.id === id)!,
          {
            color: RiskKinds[risk.kind].colour,
            weight: 16,
            opacity: 0.35,
          },
        );
    for (const track of Tracks) {
      const block = Blocks.find((b) => b.id === track.block)!;
      this.trackLine(track, { color: '#111', weight: 7, opacity: 0.8 });
      this.trackLine(track, { color: BlockColours[block.id], weight: 4 }).bindTooltip(
        this.trackTip(track),
      );
      if (block.path)
        this.trackLine(track, { color: '#111', weight: 4, dashArray: '2 5', interactive: false });
    }
    for (const block of Blocks) {
      const longest = Tracks.filter((t) => t.block === block.id).sort(
        (a, b) => blockLength(b.block) - blockLength(a.block),
      )[0];
      const middle = longest.points[Math.floor(longest.points.length / 2)];
      L.marker(toLatLng(middle), { icon: L.divIcon({ className: '', html: '', iconSize: [0, 0] }) })
        .bindTooltip(
          `${block.path ? '▧ ' : ''}${block.name} · ${Math.round(blockLength(block.id))} m`,
          {
            permanent: true,
            direction: 'top',
            offset: [0, -8],
            className: 'rail-block-label',
          },
        )
        .addTo(this.layer);
    }
    this.drawSwitches('#ffffff');
    this.drawStations(false);
    this.drawBufferStops();
    for (const s of Signals) this.signal(s, 1.3);
    for (const risk of RailRisks) {
      const colour = RiskKinds[risk.kind].colour;
      const marker = L.marker(toLatLng(risk.at), {
        icon: L.divIcon({
          className: '',
          html: `<div style="width:22px;height:22px;border-radius:50%;background:${colour};color:#fff;border:2px solid #fff;box-shadow:0 0 0 1px #000;font:bold 12px/22px sans-serif;text-align:center">${this.riskNumber(risk)}</div>`,
          iconSize: [26, 26],
          iconAnchor: [13, 36],
        }),
        title: RiskKinds[risk.kind].title,
      })
        .bindPopup(this.riskPopup(risk))
        .addTo(this.layer);
      this.popups.set(risk.id, marker);
    }
  }

  // --- C: Train view ---------------------------------------------------------------------------------------------

  private drawTrainView(train: Train): void {
    const onRoute = new Set(train.route);
    // The route as an outline in the train's colour, under the block colours.
    for (const id of onRoute)
      this.trackLine(Tracks.find((t) => t.id === id)!, {
        color: train.colour,
        weight: 15,
        opacity: 0.95,
        interactive: false,
      });
    // The train's length laid back from the far signal of each block after a path block, as part of the outline.
    const line = routeLine(train);
    const length = trainLength(train);
    line.blocks.forEach((entry, i) => {
      if (i === 0 || !line.blocks[i - 1].path) return;
      const head = entry.end;
      const tail = head - length;
      const fits = tail >= entry.start;
      L.polyline(sub(line, Math.max(fits ? tail : entry.start, 0), head).map(toLatLng), {
        color: '#ffffff',
        weight: 15,
        opacity: 0.95,
      })
        .bindTooltip(
          `${train.name} (${length} m) stopped at the signal after ${line.blocks[i - 1].name}` +
            (fits
              ? ': it clears the path block.'
              : `: ${Math.round(entry.start - tail)} m of it still in the path block.`),
        )
        .addTo(this.layer);
      if (!fits)
        L.polyline(sub(line, Math.max(tail, 0), entry.start).map(toLatLng), {
          color: '#e53935',
          weight: 15,
          opacity: 0.95,
        })
          .bindTooltip(
            `${Math.round(entry.start - tail)} m of ${train.name} left in ${line.blocks[i - 1].name}`,
          )
          .addTo(this.layer);
    });
    // Every track in its block's colour, as in B; off the route a little fainter.
    for (const track of Tracks) {
      const block = Blocks.find((b) => b.id === track.block)!;
      const on = onRoute.has(track.id);
      this.trackLine(track, { color: '#111', weight: on ? 8 : 6, opacity: on ? 0.9 : 0.5, interactive: false });
      const line = this.trackLine(track, {
        color: BlockColours[block.id],
        weight: on ? 5 : 3.5,
        opacity: on ? 1 : 0.55,
      }).bindTooltip(this.trackTip(track));
      if (on) line.on('click', () => this.focusTrack(train, track.id));
      if (block.path)
        this.trackLine(track, { color: '#111', weight: on ? 5 : 3.5, dashArray: '2 5', interactive: false });
    }
    this.drawStations(false, new Set(train.stops));
    this.drawBufferStops();
    const routeBlocks = new Set(line.blocks.map((b) => b.id));
    for (const s of Signals)
      this.signal(s, routeBlocks.has(s.into) ? 1.2 : 0.8, !routeBlocks.has(s.into));
    train.stops.forEach((stop, i) => {
      const station = TrainStations.find((s) => s.id === stop)!;
      L.marker(toLatLng(station.from), {
        icon: L.divIcon({
          className: '',
          html: `<div style="width:22px;height:22px;border-radius:50%;background:${train.colour};color:#000;border:2px solid #000;font:bold 12px/22px sans-serif;text-align:center">${i + 1}</div>`,
          iconSize: [26, 26],
          iconAnchor: [13 - i * 26, 40],
        }),
        title: `Stop ${i + 1}: ${station.name}`,
      }).addTo(this.layer);
    });
    for (const risk of this.risksOfTrain(train)) {
      const marker = L.marker(toLatLng(risk.at), {
        icon: L.divIcon({
          html: `<span style="background-color: ${RiskKinds[risk.kind].colour}"></span>`,
          className: 'design-risk',
          iconSize: [14, 14],
          iconAnchor: [7, -10],
        }),
        title: RiskKinds[risk.kind].title,
      })
        .bindPopup(this.riskPopup(risk))
        .addTo(this.layer);
      this.popups.set(risk.id, marker);
    }
  }

  // --- shared pieces ---------------------------------------------------------------------------------------------

  private trackLine(track: Track, style: L.PolylineOptions): L.Polyline {
    return L.polyline(track.points.map(toLatLng), style).addTo(this.layer);
  }

  private trackTip(track: Track): string {
    const block = Blocks.find((b) => b.id === track.block)!;
    let length = 0;
    for (let i = 1; i < track.points.length; i++)
      length += Math.hypot(
        track.points[i][0] - track.points[i - 1][0],
        track.points[i][1] - track.points[i - 1][1],
      );
    return (
      `<b>Track</b> · ${Math.round(length)} m<br>` +
      `Block <b>${block.name}</b>${block.path ? ' (path block)' : ''} · ${Math.round(blockLength(block.id))} m` +
      (block.twoWay ? '<br>Two-way track' : '') +
      '<br><i>Example data</i>'
    );
  }

  private drawSwitches(colour: string): void {
    for (const at of Switches)
      L.circleMarker(toLatLng(at), {
        radius: 3.5,
        color: '#000',
        weight: 1,
        fillColor: colour,
        fillOpacity: 1,
      })
        .bindTooltip('<b>Switch</b>: a track end joined to more than one track')
        .addTo(this.layer);
  }

  private drawStations(labels: boolean, highlighted?: Set<string>): void {
    for (const station of TrainStations) {
      const dim = highlighted && !highlighted.has(station.id);
      const opacity = dim ? 0.35 : 1;
      const tip =
        `<b>Train station</b> ${station.name}<br>` +
        `${station.platforms.length} platforms: ${station.platforms.map((p) => p.kind).join(', ')}`;
      L.polyline([station.from, station.to].map(toLatLng), {
        color: '#ff7043',
        weight: 12,
        opacity,
        lineCap: 'butt',
      })
        .bindTooltip(tip, labels ? { permanent: true, direction: 'top', offset: [0, -8] } : {})
        .addTo(this.layer);
      for (const platform of station.platforms)
        L.polyline([platform.from, platform.to].map(toLatLng), {
          color: PlatformColours[platform.kind],
          weight: 10,
          opacity,
          lineCap: 'butt',
          dashArray: platform.kind === 'empty' ? '3 2' : undefined,
        })
          .bindTooltip(`<b>Platform</b> (${platform.kind}) of ${station.name}`)
          .addTo(this.layer);
    }
  }

  private drawBufferStops(): void {
    for (const stop of BufferStops) {
      const [dx, dy] = unit(stop.at, stop.toward);
      const a: Point = [stop.at[0] - dy * 6, stop.at[1] + dx * 6];
      const b: Point = [stop.at[0] + dy * 6, stop.at[1] - dx * 6];
      L.polyline([a, b].map(toLatLng), { color: '#fafafa', weight: 5, lineCap: 'butt' })
        .bindTooltip('<b>Buffer stop</b>: closes this track end')
        .addTo(this.layer);
    }
  }

  private signal(s: Signal, scale: number, dim = false): void {
    const [dx, dy] = unit(s.at, s.toward);
    const angle = (Math.atan2(dy, dx) * 180) / Math.PI;
    const size = Math.round(18 * scale);
    // Beside the track, on the right of the way it faces, as the game builds it.
    const offset = 8 * scale;
    const [ox, oy] = [-dy * offset, dx * offset];
    const shape =
      s.kind === 'block'
        ? `<polygon points="1,1 15,8 1,15" fill="#fafafa" stroke="#000" stroke-width="1.5"/>`
        : `<polygon points="1,1 15,8 1,15" fill="#ffb300" stroke="#000" stroke-width="1.5"/><circle cx="6" cy="8" r="2.4" fill="#000"/>`;
    L.marker(toLatLng(s.at), {
      icon: L.divIcon({
        className: '',
        html: `<svg width="${size}" height="${size}" viewBox="0 0 16 16" style="transform: rotate(${angle}deg); opacity: ${dim ? 0.35 : 1}; display: block">${shape}</svg>`,
        iconSize: [size, size],
        iconAnchor: [size / 2 - ox, size / 2 - oy],
      }),
      title: `${s.kind === 'block' ? 'Block signal' : 'Path signal'} into ${this.blockName(s.into)}`,
    })
      .bindTooltip(
        `<b>${s.kind === 'block' ? 'Block signal' : 'Path signal'}</b><br>Faces <b>${this.blockName(s.into)}</b>` +
          `${Blocks.find((b) => b.id === s.into)?.path ? ' (a path block)' : ''}<br><i>Example data</i>`,
      )
      .addTo(this.layer);
  }

  private riskPopup(risk: RailRisk): string {
    const kind = RiskKinds[risk.kind];
    return (
      `<b>${kind.title}</b><br>${risk.text}<br><span style="opacity:.7">${kind.source}</span>` +
      `<br><i style="color:#e65100">Example data, made up for the prototype</i>`
    );
  }
}

function unit(from: Point, toward: Point): [number, number] {
  const [dx, dy] = [toward[0] - from[0], toward[1] - from[1]];
  const length = Math.hypot(dx, dy) || 1;
  return [dx / length, dy / length];
}

interface RouteLine {
  points: Point[];
  distances: number[];
  blocks: { id: string; name: string; path: boolean; start: number; end: number }[];
}

/** The route as one line, each track turned to follow on from the last. */
function routeLine(train: Train): RouteLine {
  const points: Point[] = [];
  const distances: number[] = [];
  const blocks: RouteLine['blocks'] = [];
  const same = (a: Point, b: Point) => Math.hypot(a[0] - b[0], a[1] - b[1]) < 0.5;
  train.route.forEach((id, i) => {
    const track = Tracks.find((t) => t.id === id)!;
    let pts = track.points;
    if (i === 0) {
      const next = Tracks.find((t) => t.id === train.route[1]);
      if (next && !next.points.some((p) => same(p, pts.at(-1)!))) pts = [...pts].reverse();
    } else if (!same(pts[0], points.at(-1)!)) pts = [...pts].reverse();
    const start = distances.at(-1) ?? 0;
    for (const p of points.length ? pts.slice(1) : pts) {
      const last = points.at(-1);
      distances.push(last ? distances.at(-1)! + Math.hypot(p[0] - last[0], p[1] - last[1]) : 0);
      points.push(p);
    }
    const block = Blocks.find((b) => b.id === track.block)!;
    const end = distances.at(-1)!;
    if (blocks.at(-1)?.id === block.id) blocks.at(-1)!.end = end;
    else blocks.push({ id: block.id, name: block.name, path: block.path, start, end });
  });
  return { points, distances, blocks };
}

function sub(line: RouteLine, from: number, to: number): Point[] {
  const at = (d: number): Point => {
    for (let i = 1; i < line.points.length; i++)
      if (line.distances[i] >= d) {
        const t = (d - line.distances[i - 1]) / (line.distances[i] - line.distances[i - 1] || 1);
        const [a, b] = [line.points[i - 1], line.points[i]];
        return [a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t];
      }
    return line.points.at(-1)!;
  };
  return [
    at(from),
    ...line.points.filter((_, i) => line.distances[i] > from && line.distances[i] < to),
    at(to),
  ];
}
