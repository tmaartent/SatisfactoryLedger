// PROTOTYPE (#565), throwaway: three variants of how power looks on the world map and in a Power tab, switchable with
// ?variant=A|B|C on /snapshots/:id/map. Real power of the owner's world. Branch prototype/power-on-the-map, never merged.
import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, DestroyRef, effect, inject, input, resource, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import * as L from 'leaflet';

import { loaded } from '../../shared/loaded';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { BalanceBar } from './balance-bar';
import { Grid, loadPower, Point, PowerSwitch, sidesWithout, switchName, Variant, watts } from './power-prototype-data';

const GridColours = ['#ffca28', '#4dd0e1', '#ba68c8', '#81c784', '#f06292', '#a1887f', '#90a4ae', '#dce775', '#7986cb'];
const Dead = '#ff5252';
const Core = '#cfd8dc';
export const GroupColours: Record<number, string> = {
  0: '#81c784', 1: '#4dd0e1', 2: '#64b5f6', 3: '#ba68c8', 4: '#f06292', 5: '#ff8a65', 6: '#ff7043', 7: '#ff5252', 8: '#d50000',
};
const Bolt = 'M11 21h-1l1-7H7.5c-.88 0-.33-.75-.31-.78C8.48 10.94 10.42 7.54 13.01 3h1l-1 7h3.51c.4 0 .62.19.4.66C12.97 17.55 11 21 11 21z';
const UseColour = '#4fc3f7';
const MakeColour = '#ffca28';
type Figure = 'now' | 'all' | 'peak';
interface Bubble { id: string; name: string; x: number; y: number; use: Record<Figure, number>; make: Record<Figure, number>; n: number; parts: Set<number>; own: boolean; points: Point[] }

@Component({
  selector: 'app-power-prototype',
  imports: [NgTemplateOutlet, SidebarTab, MatIconModule, BalanceBar],
  templateUrl: './power-prototype.html',
  styleUrl: './power-prototype.scss',
})
export class PowerPrototype {
  readonly map = input<L.Map>();
  readonly variant = input<Variant>('A');
  readonly session = input<string>();
  readonly fit = input<(bounds: L.LatLngBounds) => void>();

  private readonly file = resource({ params: () => this.session(), loader: ({ params }) => loadPower(params) });
  protected readonly power = computed(() => loaded(this.file) ?? null);
  protected readonly layerOn = signal(true);
  private readonly tabs = inject(SidebarTabs);
  /** The Power tab is open and its layer on: the map is about power now. */
  readonly inFront = computed(() => this.layerOn() && !!this.power() && this.tabs.current()?.key === 'power' && !this.tabs.collapsed());
  protected readonly chosenGrid = signal<number | null>(null);
  protected readonly chosenSwitch = signal<string | null>(null);
  protected readonly chosenFactory = signal<string | null>(null);
  protected readonly triedOff = signal<ReadonlySet<string>>(new Set());
  protected readonly figure = signal<Figure>('now');
  protected readonly zoom = signal(-3);
  protected readonly watts = watts;
  protected readonly switchName = switchName;
  protected readonly groupColours = GroupColours;
  protected readonly figures: { key: Figure; label: string }[] = [
    { key: 'now', label: 'Now' }, { key: 'all', label: 'Everything running' }, { key: 'peak', label: 'Peak' },
  ];

  protected readonly powered = computed(() => this.power()?.grids.filter((g) => g.makeAll > 0) ?? []);
  protected readonly dead = computed(() => this.power()?.grids.filter((g) => g.makeAll === 0 && !g.gone) ?? []);
  protected readonly main = computed(() => this.powered()[0] ?? null);

  protected readonly byId = computed(() => new Map(this.power()?.switches.map((s) => [s.id, s]) ?? []));
  /** What each switch does by itself: nothing, shed users, or split off a grid with plants of its own. */
  protected readonly effects = computed(() => {
    const power = this.power();
    const main = this.main();
    return new Map(
      power?.switches.map((s) => {
        const grid = power.grids[s.grid] ?? main;
        const sides = s.on ? sidesWithout(power, grid, new Set([s.id])) : [];
        return [s.id, sides[1] ?? null];
      }) ?? [],
    );
  });
  protected readonly groups = computed(() => {
    const power = this.power();
    if (!power) return [];
    const inMain = power.switches.filter((s) => s.kind === 'priority');
    return [8, 7, 6, 5, 4, 3, 2, 1, 0]
      .map((priority) => ({
        priority,
        switches: inMain.filter((s) => s.priority === priority)
          .sort((a, b) => (this.effects().get(b.id)?.now ?? 0) - (this.effects().get(a.id)?.now ?? 0)),
      }))
      .filter((group) => group.switches.length > 0);
  });
  protected readonly plain = computed(() => this.power()?.switches.filter((s) => s.kind === 'plain') ?? []);
  protected readonly sides = computed(() => {
    const power = this.power();
    const main = this.main();
    return power && main ? sidesWithout(power, main, this.triedOff()) : [];
  });
  /** The main grid's bar with what is tried off taken away. */
  protected readonly kept = computed(() => {
    const main = this.main();
    const rest = this.sides()[0];
    const power = this.power();
    if (!main || !rest || !power) return null;
    return { ...main, now: rest.now, all: rest.all, makeNow: rest.makeNow, peak: rest.parts.reduce((sum, part) => sum + power.parts[part].peak, 0) };
  });
  protected readonly shed = computed(() => this.sides().slice(1).filter((side) => side.now > 0 || side.makeNow > 0));
  protected readonly shedNow = computed(() => this.shed().reduce((sum, side) => sum + side.now, 0));
  private readonly shedParts = computed(() => new Set(this.sides().slice(1).flatMap((side) => side.parts)));

  /** The switch closest to each part: the one that cuts off the fewest parts along with it. */
  protected readonly behind = computed(() => {
    const found = new Map<number, PowerSwitch>();
    for (const s of this.power()?.switches ?? []) {
      if (!s.on) continue;
      const cut = this.effects().get(s.id);
      if (!cut || cut.makeNow > 0) continue;
      for (const part of cut.parts) {
        const before = found.get(part);
        if (!before || cut.parts.length < this.effects().get(before.id)!.parts.length) found.set(part, s);
      }
    }
    return found;
  });

  protected readonly bubbles = computed(() => {
    const power = this.power();
    if (!power) return [];
    const held = new Map<string, Bubble>();
    const owned = new Map<string, string>();
    for (const p of power.points) if (p.fac) owned.set(p.id, p.fac);
    for (const p of power.points) {
      if (p.k === 'battery') continue;
      const makes = p.k !== 'user';
      const key = p.fac ?? `${makes ? 'plant' : 'loose'}:${makes ? p.name : ''}:${Math.round(p.x / 400)}:${Math.round(p.y / 400)}`;
      let b = held.get(key);
      if (!b) held.set(key, (b = {
        id: key, name: p.fac ? power.factories[p.fac].name : makes ? p.name : 'Of no factory', x: 0, y: 0, n: 0,
        use: { now: 0, all: 0, peak: 0 }, make: { now: 0, all: 0, peak: 0 }, parts: new Set(), own: !!p.fac, points: [],
      }));
      b.n++; b.x += p.x; b.y += p.y; b.parts.add(p.part); b.points.push(p);
      if (makes) { b.make.now += p.make ?? 0; b.make.all += p.makeAll ?? 0; b.make.peak += p.makeAll ?? 0; }
      else { b.use.now += p.now; b.use.all += p.all ?? 0; b.use.peak += p.peak ?? 0; }
    }
    return [...held.values()].map((b) => ({ ...b, x: b.x / b.n, y: b.y / b.n }));
  });
  protected readonly users = computed(() => this.bubbles().filter((b) => b.own && b.use.peak > 0).sort((a, b) => b.use[this.figure()] - a.use[this.figure()]));
  protected readonly loose = computed(() => {
    const sums = new Map<string, { name: string; n: number; now: number; all: number; peak: number }>();
    for (const g of this.power()?.grids ?? []) for (const o of g.others) {
      const s = sums.get(o.name) ?? { name: o.name, n: 0, now: 0, all: 0, peak: 0 };
      s.n += o.n; s.now += o.now; s.all += o.all; s.peak += o.peak;
      sums.set(o.name, s);
    }
    return [...sums.values()].sort((a, b) => b[this.figure()] - a[this.figure()]);
  });
  protected readonly most = computed(() => Math.max(1, this.users()[0]?.use[this.figure()] ?? 1, this.loose()[0]?.[this.figure()] ?? 1));

  private readonly layer = L.layerGroup();
  private renderer?: L.SVG;

  constructor() {
    effect((cleanup) => {
      const map = this.map();
      if (!map) return;
      if (!map.getPane('power')) map.createPane('power').style.zIndex = '455';
      this.renderer = L.svg({ pane: 'power', padding: 0.3 });
      this.layer.addTo(map);
      const zoomed = () => this.zoom.set(map.getZoom());
      zoomed();
      map.on('zoomend', zoomed);
      cleanup(() => map.off('zoomend', zoomed));
    });
    effect(() => {
      const map = this.map();
      if (!map) return;
      map.getContainer().classList.toggle('power-in-front', this.inFront());
    });
    effect(() => { this.variant(); this.clear(); });
    effect(() => this.draw());
    inject(DestroyRef).onDestroy(() => this.layer.remove());
  }

  protected clear(): void {
    this.chosenGrid.set(null);
    this.chosenSwitch.set(null);
    this.chosenFactory.set(null);
  }
  protected colourOf(grid: Grid): string {
    return grid.makeAll === 0 ? Dead : GridColours[this.powered().indexOf(grid) % GridColours.length];
  }
  protected switchesOf(grid: Grid): PowerSwitch[] {
    return (this.power()?.switches ?? []).filter((s) => s.a !== null && s.b !== null && (grid.parts.includes(s.a) || grid.parts.includes(s.b)))
      .sort((a, b) => Number(a.on) - Number(b.on) || b.priority - a.priority || switchName(a).localeCompare(switchName(b)));
  }
  protected otherSide(s: PowerSwitch, grid: Grid): Grid | null {
    const parts = this.power()!.parts;
    const other = [s.a, s.b].map((p) => (p === null ? null : parts[p].grid)).find((g) => g !== grid.id);
    return other === undefined || other === null ? null : this.power()!.grids[other];
  }
  protected does(s: PowerSwitch): string {
    if (!s.on) return s.round || !this.crosses(s) ? 'off, but both sides are joined another way' : 'off: splits two grids';
    const side = this.effects().get(s.id);
    if (!side) return 'sheds nothing: another wire goes round it';
    return side.makeNow > 0
      ? `splits off a grid that uses ${watts(side.now)} and makes ${watts(side.makeNow)}`
      : `sheds ${watts(side.now)}`;
  }
  private crosses(s: PowerSwitch): boolean {
    const parts = this.power()!.parts;
    return s.a !== null && s.b !== null && parts[s.a].grid !== parts[s.b].grid;
  }
  protected chooseGrid(grid: Grid): void {
    const next = this.chosenGrid() === grid.id ? null : grid.id;
    this.clear();
    this.chosenGrid.set(next);
    if (next !== null) this.show(new Set(grid.parts));
  }
  protected chooseSwitch(s: PowerSwitch): void {
    const next = this.chosenSwitch() === s.id ? null : s.id;
    const grid = this.chosenGrid();
    this.clear();
    this.chosenGrid.set(this.variant() === 'A' ? grid : null);
    this.chosenSwitch.set(next);
    const side = this.effects().get(s.id);
    if (next) this.show(new Set(side && side.parts.length < 5 ? side.parts : []), [[-s.y, s.x]]);
  }
  protected chooseFactory(id: string): void {
    const next = this.chosenFactory() === id ? null : id;
    const grid = this.chosenGrid();
    this.clear();
    this.chosenGrid.set(this.variant() === 'A' ? grid : null);
    this.chosenFactory.set(next);
    const at = this.power()!.points.filter((p) => p.fac === id).map((p): [number, number] => [-p.y, p.x]);
    if (next && at.length) this.fit()?.(L.latLngBounds(at));
  }
  protected tryOff(switches: PowerSwitch[]): void {
    const next = new Set(this.triedOff());
    const all = switches.every((s) => next.has(s.id));
    for (const s of switches) if (all) next.delete(s.id); else next.add(s.id);
    this.triedOff.set(next);
  }
  protected allOff(switches: PowerSwitch[]): boolean {
    return switches.every((s) => this.triedOff().has(s.id));
  }
  protected putBack(): void { this.triedOff.set(new Set()); }
  protected switchOf(bubble: Bubble): PowerSwitch | null {
    return [...bubble.parts].map((p) => this.behind().get(p)).find((s) => s) ?? null;
  }
  protected share(n: number, of: number): string { return of > 0 ? `${Math.round((100 * n) / of)}%` : ''; }
  protected minutesLeft(grid: Grid): string | null {
    const short = grid.now - grid.makeNow;
    return grid.batteries && short > 0 ? `${Math.round((60 * grid.batteries.store) / short)} min` : null;
  }
  protected offIn(switches: PowerSwitch[]): PowerSwitch[] { return switches.filter((s) => !s.on); }
  protected onIn(switches: PowerSwitch[]): PowerSwitch[] { return switches.filter((s) => s.on); }

  private show(parts: ReadonlySet<number>, also: [number, number][] = []): void {
    const at = this.power()!.wires.filter((w) => parts.has(w[4])).flatMap((w): [number, number][] => [[-w[1], w[0]], [-w[3], w[2]]]);
    for (const p of this.power()!.points) if (parts.has(p.part)) at.push([-p.y, p.x]);
    if (at.length + also.length) this.fit()?.(L.latLngBounds([...at, ...also]));
  }

  private draw(): void {
    const power = this.power();
    const variant = this.variant();
    const on = this.layerOn();
    if (!this.map()) return;
    this.layer.clearLayers();
    if (!on || !power) return;
    if (variant === 'A') this.drawGrids();
    if (variant === 'B') this.drawBehind();
    if (variant === 'C') this.drawBubbles();
  }

  private lines(parts: (part: number) => boolean, style: L.PolylineOptions): L.Polyline | null {
    const at = this.power()!.wires.filter((w) => parts(w[4])).map((w): [number, number][] => [[-w[1], w[0]], [-w[3], w[2]]]);
    if (!at.length) return null;
    return L.polyline(at, { pane: 'power', renderer: this.renderer, smoothFactor: 1, interactive: false, ...style }).addTo(this.layer);
  }
  private ring(x: number, y: number, radius: number, style: L.CircleMarkerOptions): L.CircleMarker {
    return L.circleMarker([-y, x], { pane: 'power', renderer: this.renderer, radius, weight: 2, ...style }).addTo(this.layer);
  }
  private pylon(x: number, y: number): void {
    const size = this.zoom() >= 0 ? 20 : this.zoom() >= -1 ? 15 : 11;
    const mast = 'M8 22 11 3h2l3 19M5 8h14M3.5 12h17M9.4 14l5.6 8M14.6 14 9 22';
    L.marker([-y, x], { pane: 'power', icon: L.divIcon({ className: '', iconSize: [size, size], html:
      `<svg viewBox="0 0 24 24" width="${size}" height="${size}" style="display:block" fill="none" stroke-linecap="round"><path d="${mast}" stroke="#0b1114" stroke-width="6"/><path d="${mast}" stroke="#fff" stroke-width="2"/></svg>` }) })
      .bindTooltip('Power tower').addTo(this.layer);
  }
  private badge(x: number, y: number, colour: string, powered: boolean, faded: boolean): L.Marker {
    const size = powered ? 20 : 16;
    return L.marker([-y, x], {
      pane: 'power', opacity: faded ? 0.35 : 1,
      icon: L.divIcon({ className: '', iconSize: [size, size], html:
        `<svg viewBox="0 0 24 24" width="${size}" height="${size}" style="display:block;border-radius:50%;box-sizing:border-box;box-shadow:0 0 0 2px #0b1114;` +
        (powered ? `background:${colour}"><path d="${Bolt}" fill="#0b1114"/></svg>` : `background:#0b1114;border:2px solid ${colour}"><path d="${Bolt}" fill="${colour}"/></svg>`) }),
    }).addTo(this.layer);
  }
  /** Where the chosen grid's power is made: generators of a kind within 900 m of each other are one label. */
  private plantLabels(grid: Grid): void {
    const held = new Set(grid.parts);
    const plants: { name: string; x: number; y: number; n: number; make: number }[] = [];
    for (const p of this.power()!.points) {
      if (p.k !== 'gen' || !held.has(p.part)) continue;
      const near = plants.find((q) => q.name === p.name && Math.hypot(q.x / q.n - p.x, q.y / q.n - p.y) < 900);
      if (near) { near.x += p.x; near.y += p.y; near.n++; near.make += p.make ?? 0; }
      else plants.push({ name: p.name, x: p.x, y: p.y, n: 1, make: p.make ?? 0 });
    }
    const map = this.map()!;
    const taken: L.Point[] = [];
    for (const q of plants.filter((one) => one.make > 0.01 * grid.makeNow).sort((a, b) => b.make - a.make)) {
      // Labels that would cover each other go one below the other.
      const at = map.latLngToLayerPoint([-q.y / q.n, q.x / q.n]);
      const spot = at.clone();
      while (taken.some((t) => Math.abs(t.x - spot.x) < 110 && Math.abs(t.y - spot.y) < 22)) spot.y += 22;
      taken.push(spot);
      L.marker([-q.y / q.n, q.x / q.n], { pane: 'power', interactive: false, zIndexOffset: 500, icon: L.divIcon({ className: '', iconSize: [0, 0], html:
        `<div style="position:absolute;transform:translate(-50%,calc(-50% + ${spot.y - at.y}px));display:flex;align-items:center;gap:3px;padding:2px 8px 2px 4px;border-radius:99px;background:#0b1114e6;border:1.5px solid ${this.colourOf(grid)};color:#fff;font:600 11px Roboto,sans-serif;white-space:nowrap">` +
        `<svg viewBox="0 0 24 24" width="14" height="14"><path d="${Bolt}" fill="${this.colourOf(grid)}"/></svg>${q.name.split(/[- ]/)[0]} ${watts(q.make)}</div>` }) }).addTo(this.layer);
    }
  }
  private diamond(s: PowerSwitch, colour: string, label: string | null, faded = false): void {
    const off = !s.on || this.triedOff().has(s.id);
    L.marker([-s.y, s.x], {
      pane: 'power', opacity: faded ? 0.35 : 1,
      icon: L.divIcon({ className: '', iconSize: [0, 0], html:
        `<div style="position:absolute;transform:translate(-9px,-9px);display:flex;align-items:center;gap:5px;white-space:nowrap">` +
        `<span style="width:16px;height:16px;transform:rotate(45deg) scale(.8);background:${off ? '#263238' : colour};border:2px solid ${off ? Dead : '#102027'};display:grid;place-items:center">` +
        `<b style="transform:rotate(-45deg);font:700 11px sans-serif;color:${off ? '#fff' : '#102027'}">${s.priority || ''}</b></span>` +
        (label ? `<span style="font:600 11px sans-serif;color:#fff;background:#102027cc;padding:1px 5px;border-radius:4px">${label}</span>` : '') + `</div>` }),
    })
      .bindTooltip(`<b>${switchName(s)}</b>${s.priority ? ` · group ${s.priority}` : s.kind === 'priority' ? ' · never off by itself' : ''}<br>${s.on ? 'On' : 'Off'} · ${this.does(s)}`)
      .on('click', (e) => { L.DomEvent.stopPropagation(e); this.chooseSwitch(s); })
      .addTo(this.layer);
  }
  private equipment(faded: (part: number) => boolean): void {
    const power = this.power()!;
    const zoom = this.zoom();
    // Each kind is one path of dots, so thousands of them stay one element.
    const dots = (kind: number, weight: number, lineCap: 'round' | 'square', color: string) => {
      const at = power.poles.filter((p) => p[3] === kind && !faded(p[2])).map(([x, y]): [number, number][] => [[-y, x], [-y, x + 0.01]]);
      if (at.length) L.polyline(at, { pane: 'power', renderer: this.renderer, interactive: false, smoothFactor: 0, noClip: true, weight, lineCap, color, opacity: 1 }).addTo(this.layer);
    };
    if (zoom >= 0) { dots(2, 5, 'square', '#0b1114'); dots(2, 3, 'square', '#b0bec5'); dots(0, 7, 'round', '#0b1114'); dots(0, 4.5, 'round', '#fff'); }
    if (zoom >= -2) for (const [x, y, part, kind] of power.poles) if (kind === 1 && !faded(part)) this.pylon(x, y);
    if (zoom < -1) return;
    for (const p of power.points) {
      if (p.k === 'user' || faded(p.part)) continue;
      const text = p.k === 'battery' ? `<b>Power storage</b><br>${Math.round(p.store ?? 0)} of 100 MWh` : `<b>${p.name}</b><br>makes ${watts(p.make ?? 0)} now`;
      this.ring(p.x, p.y, p.k === 'battery' ? 5 : 6, { color: p.k === 'battery' ? '#69f0ae' : p.make ? MakeColour : Dead, fillOpacity: 0.25 }).bindTooltip(text);
    }
  }
  private litFactory(): void {
    const id = this.chosenFactory();
    if (!id) return;
    for (const p of this.power()!.points) if (p.fac === id) this.ring(p.x, p.y, 5, { color: '#fff', fillColor: UseColour, fillOpacity: 0.9, weight: 1.5 }).bindTooltip(`<b>${p.name}</b><br>${watts(p.now)} now · ${watts(p.all ?? 0)} running`);
  }

  private drawGrids(): void {
    const power = this.power()!;
    const chosen = this.chosenGrid();
    const s = this.chosenSwitch();
    const cut = s ? new Set(this.effects().get(s)?.parts ?? []) : null;
    for (const grid of power.grids) {
      if (grid.gone) continue;
      const lit = chosen === null || chosen === grid.id;
      const thin = (this.zoom() < -1.5 ? 1.1 : 1.8) + (chosen === grid.id ? 0.4 : 0);
      const colour = this.colourOf(grid);
      const held = new Set(grid.parts);
      const says = `<b>${grid.name}</b>${grid.mostly ? `, ${grid.mostly}` : ''}<br>${grid.makeAll ? 'uses' : 'asks for'} ${watts(grid.now)}` + (grid.makeAll ? ` of ${watts(grid.makeNow)}` : ' · without power');
      if (lit && !cut) this.lines((p) => held.has(p), { color: '#0b1114', weight: thin + (chosen === grid.id ? 2.5 : 2), opacity: 0.75 });
      const wires = this.lines((p) => held.has(p), {
        color: colour, weight: thin, opacity: !lit ? 0.2 : cut ? 0.35 : 1,
        dashArray: grid.makeAll ? undefined : '5 4', interactive: true,
      });
      wires?.bindTooltip(says, { sticky: true }).on('click', (e) => { L.DomEvent.stopPropagation(e); this.chooseGrid(grid); });
      // A small grid would disappear on the whole map.
      const at = power.points.filter((p) => held.has(p.part));
      if (grid !== this.main() && at.length && this.zoom() < 0) {
        const x = at.reduce((sum, p) => sum + p.x, 0) / at.length;
        const y = at.reduce((sum, p) => sum + p.y, 0) / at.length;
        this.badge(x, y, colour, grid.makeAll > 0, !lit)
          .bindTooltip(says).on('click', (e) => { L.DomEvent.stopPropagation(e); this.chooseGrid(grid); });
      }
    }
    if (cut) this.lines((p) => cut.has(p), { color: '#fff', weight: 3, opacity: 1 });
    if (chosen !== null && !cut && this.zoom() < -1) this.plantLabels(power.grids[chosen]);
    for (const one of power.switches) if (this.zoom() >= -1.5 || !one.on || one.id === s) this.diamond(one, '#eceff1', one.id === s ? switchName(one) : null, chosen !== null && one.grid !== chosen);
    this.equipment((p) => chosen !== null && power.parts[p].grid !== chosen);
    this.litFactory();
  }

  private drawBehind(): void {
    const power = this.power()!;
    const chosen = this.chosenSwitch();
    const cut = chosen ? new Set(this.effects().get(chosen)?.parts ?? []) : null;
    const shed = this.shedParts();
    const behind = this.behind();
    const colourOf = (part: number) => {
      const s = behind.get(part);
      return power.parts[part].grid !== this.main()?.id ? '#78909c' : s ? GroupColours[s.priority] : Core;
    };
    const byColour = new Map<string, Set<number>>();
    for (const part of power.parts) {
      if (shed.has(part.id)) continue;
      const colour = colourOf(part.id);
      byColour.set(colour, (byColour.get(colour) ?? new Set()).add(part.id));
    }
    for (const [colour, parts] of byColour)
      this.lines((p) => parts.has(p) && !cut?.has(p), { color: colour, weight: colour === Core ? 1.5 : 2.5, opacity: cut ? 0.25 : colour === Core ? 0.55 : 0.95 });
    this.lines((p) => shed.has(p), { color: Dead, weight: 2.5, dashArray: '4 4', opacity: 0.95 });
    if (cut) this.lines((p) => cut.has(p) && !shed.has(p), { color: '#fff', weight: 3.5, opacity: 1 });
    for (const s of power.switches)
      this.diamond(s, GroupColours[s.priority], s.id === chosen || (this.zoom() >= -1 && s.name) ? switchName(s) : null, chosen !== null && s.id !== chosen);
  }

  private drawBubbles(): void {
    const figure = this.figure();
    const chosen = this.chosenFactory();
    const size = Math.pow(2, Math.max(0, this.zoom() + 3) * 0.35);
    const radius = (mw: number) => Math.max(2.5, Math.sqrt(mw) * 0.22) * size;
    const picked = this.bubbles().find((b) => b.id === chosen);
    if (picked) this.lines((p) => picked.parts.has(p), { color: '#fff', weight: 2, opacity: 0.9 });
    const drawn = this.bubbles().flatMap((b) => [
      { b, mw: b.make[figure], colour: MakeColour, verb: 'makes' }, { b, mw: b.use[figure], colour: UseColour, verb: 'uses' },
    ]).filter((d) => d.mw > 0.5).sort((x, y) => y.mw - x.mw);
    for (const { b, mw, colour, verb } of drawn) {
      const faded = chosen !== null && chosen !== b.id;
      const via = this.switchOf(b);
      this.ring(b.x, b.y, radius(mw), { color: colour, weight: b.own || verb === 'makes' ? 2 : 1, opacity: faded ? 0.3 : 1, fillOpacity: faded ? 0.08 : b.own || verb === 'makes' ? 0.35 : 0.12, dashArray: b.own || verb === 'makes' ? undefined : '3 3' })
        .bindTooltip(`<b>${b.name}</b><br>${verb} ${watts(mw)}${via ? `<br>◆ ${switchName(via)}${via.priority ? `, group ${via.priority}` : ''}` : ''}`)
        .on('click', (e) => { L.DomEvent.stopPropagation(e); this.chooseFactory(b.id); });
      if (mw > 1500 && (b.own || verb === 'makes') && !faded && this.zoom() >= -2.5)
        L.marker([-b.y, b.x], { pane: 'power', interactive: false, icon: L.divIcon({ className: '', iconSize: [0, 0], html: `<div style="position:absolute;transform:translate(-50%,-50%);font:600 11px sans-serif;color:#fff;text-shadow:0 0 3px #000,0 0 3px #000;text-align:center;white-space:nowrap">${b.name}<br>${watts(mw)}</div>` }) }).addTo(this.layer);
    }
    this.litFactory();
  }
}
