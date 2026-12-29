// PROTOTYPE #536, throwaway: foundations and a factory's floors on the 2D map. The owner chose D (roof plan, lift panel with one floor or all, no layer button) from three variants on the map page, switchable via ?variant=:
// A one flat wash + the lift panel on the map, B a roof plan with edges + the floors in the Factories tab, C see-through layers in their factory's colour + a stepper.
import { Component, computed, effect, input, resource, Signal, signal, untracked } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import * as L from 'leaflet';

import { FootprintDocument } from '../../api/models/footprint-document';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { areaAround, buildingBoxes, sampleCurve3d } from '../area/area-model';
import { factoryColour, TracedFactory } from '../area/factory-outlines';
import { Data, Floor, floorsOf, Found, Piece, Slabs, stopAt } from '../area/foundations-prototype';
import { sampleCurve, toMapPoint } from './map-model';

export type MapLook = 'wash' | 'plan' | 'layers';
export type LiftPlace = 'map' | 'tab' | 'stepper';
interface Preset {
  key: string;
  name: string;
  look: MapLook;
  lift: LiftPlace;
  hidden: 'gone' | 'ghost';
  strength: number;
}
export const mapVariants: Preset[] = [
  { key: 'D', name: 'chosen: roof plan, one floor or all', look: 'plan', lift: 'map', hidden: 'gone', strength: 50 },
  { key: 'A', name: 'flat wash, lift on the map', look: 'wash', lift: 'map', hidden: 'gone', strength: 35 },
  { key: 'B', name: 'roof plan, floors in the tab', look: 'plan', lift: 'tab', hidden: 'ghost', strength: 50 },
  { key: 'C', name: 'coloured layers, stepper', look: 'layers', lift: 'stepper', hidden: 'gone', strength: 20 },
];
export const mapLooks: { key: MapLook; name: string }[] = [
  { key: 'wash', name: 'One flat wash' },
  { key: 'plan', name: 'Roof plan: the top one covers, with edges' },
  { key: 'layers', name: 'See-through layers, factory colours' },
];
export const liftPlaces: { key: LiftPlace; name: string }[] = [
  { key: 'map', name: 'Lift panel on the map' },
  { key: 'tab', name: 'In the Factories tab' },
  { key: 'stepper', name: 'Stepper on top' },
];

interface Drawn {
  slab: number;
  top: number;
  path: Path2D;
  x0: number;
  y0: number;
  x1: number;
  y1: number;
}

function drawnSlabs(pieces: readonly Piece[], slabs: Slabs): Drawn[] {
  const groups = new Map<number, Piece[]>();
  for (const piece of pieces) {
    const together = piece[8] === -1 ? -1e6 - Math.round((piece[2] + piece[6]) / 100) : piece[8];
    const known = groups.get(together);
    if (known) known.push(piece);
    else groups.set(together, [piece]);
  }
  return [...groups]
    .map(([together, all]) => {
      const drawn: Drawn = {
        slab: Math.max(-1, together),
        top: together < 0 ? all[0][2] + all[0][6] : slabs.top(together),
        path: new Path2D(), x0: Infinity, y0: Infinity, x1: -Infinity, y1: -Infinity,
      };
      for (const [x, y, , yaw, hx, hy] of all) {
        const [c, s] = [Math.cos(yaw), Math.sin(yaw)];
        [[-1, -1], [1, -1], [1, 1], [-1, 1]].forEach(([a, b], i) => {
          const px = x + a * hx * c - b * hy * s;
          const py = y + a * hx * s + b * hy * c;
          if (i === 0) drawn.path.moveTo(px, py);
          else drawn.path.lineTo(px, py);
          drawn.x0 = Math.min(drawn.x0, px);
          drawn.x1 = Math.max(drawn.x1, px);
          drawn.y0 = Math.min(drawn.y0, py);
          drawn.y1 = Math.max(drawn.y1, py);
        });
        drawn.path.closePath();
      }
      return drawn;
    })
    .sort((a, b) => a.top - b.top);
}

// One canvas under the buildings, drawn anew after each move and scaled by Leaflet while it zooms.
type Paint = (canvas: HTMLCanvasElement, transform: DOMMatrix, seen: Drawn, pixel: number) => void;
const FoundationsCanvas = (L.Renderer as unknown as { extend(o: object): new (o: object) => L.Layer & { _update(): void } }).extend({
  _initContainer(this: { _container: HTMLCanvasElement }) {
    this._container = document.createElement('canvas');
  },
  _destroyContainer(this: { _container?: HTMLCanvasElement }) {
    this._container?.remove();
    delete this._container;
  },
  _update(this: { _map: L.Map & { _animatingZoom: boolean }; _bounds?: L.Bounds; _container: HTMLCanvasElement; options: { paint: Paint } }) {
    if (!this._map || (this._map._animatingZoom && this._bounds)) return;
    (L.Renderer.prototype as unknown as { _update(): void })._update.call(this);
    const [bounds, size] = [this._bounds!, this._bounds!.getSize()];
    const min = bounds.min!;
    const dpr = window.devicePixelRatio;
    L.DomUtil.setPosition(this._container, min);
    this._container.width = size.x * dpr;
    this._container.height = size.y * dpr;
    this._container.style.width = `${size.x}px`;
    this._container.style.height = `${size.y}px`;
    const metre = this._map.getZoomScale(this._map.getZoom(), 0);
    const origin = this._map.getPixelOrigin();
    const k = metre / 100;
    const [left, top] = [origin.x + min.x, origin.y + min.y];
    this.options.paint(
      this._container,
      new DOMMatrix([dpr * k, 0, 0, dpr * k, -dpr * left, -dpr * top]),
      { x0: left / k, y0: top / k, x1: (left + size.x) / k, y1: (top + size.y) / k } as Drawn,
      1 / k,
    );
  },
});

interface View {
  variant: Signal<string>;
  id: () => string | undefined;
  world: () => WorldMapResponse | undefined;
  factories: () => readonly TracedFactory[] | undefined;
  factoryId: () => string | null;
  connected: () => ReadonlySet<string> | null;
  buildings: { shapes: ReadonlyMap<string, L.Path>; drawn: () => number };
}

export type MapFoundations = ReturnType<typeof foundationsOnTheMap>;

export function foundationsOnTheMap(view: View) {
  const data = resource({
    params: () => (view.id() ? { id: view.id() } : undefined),
    loader: async ({ params }): Promise<Data | null> => {
      const answer = await fetch(`/prototype-foundations/${params.id}.json`);
      return answer.headers.get('content-type')?.includes('json') ? answer.json() : null;
    },
  });
  const [look, lift, hidden] = [signal<MapLook>('wash'), signal<LiftPlace>('map'), signal<'gone' | 'ghost'>('gone')];
  const [strength, tone, on, took] = [signal(35), signal<'light' | 'dark'>('light'), signal(true), signal('')];
  effect(() => {
    const preset = mapVariants.find(({ key }) => key === view.variant()) ?? mapVariants[0];
    look.set(preset.look);
    lift.set(preset.lift);
    hidden.set(preset.hidden);
    strength.set(preset.strength);
  });

  const slabs = computed(() => {
    const [pieces, world, factories] = [data.hasValue() ? data.value() : null, view.world(), view.factories()];
    return pieces && world && factories ? new Slabs(pieces, world, factories) : null;
  });
  const drawn = computed(() => {
    const all = slabs();
    return all ? drawnSlabs(all.pieces, all) : [];
  });
  const found = computed<Found | null>(() => {
    const [all, world, connected] = [slabs(), view.world(), view.connected()];
    const factory = view.factories()?.find((one) => one.factoryId === view.factoryId());
    if (!all || !world || !factory || !connected) return null;
    const members = new Set(factory.machines.map(({ id }) => id));
    const footprints = new Map(world.footprints.map((f): [string, FootprintDocument] => [f.id, f]));
    const area = areaAround(
      [...world.machines, ...world.consumers]
        .filter(({ id }) => members.has(id))
        .flatMap((building) => buildingBoxes(building, footprints).flat()),
      1500,
    );
    return area && floorsOf(all, factory, connected, area, 0.75, 400);
  });
  const floors = computed<Floor[]>(() => found()?.floors ?? []);
  const hasFloors = computed(() => floors().filter((floor) => !floor.roof).length >= 2);
  const shown = signal<ReadonlySet<number>>(new Set());
  const everything = () => new Set(floors().map((floor) => floor.index));
  effect(() => shown.set(everything()));
  const filtered = computed(() => hasFloors() && shown().size < floors().length);
  const setRange = (a: number, b: number) =>
    shown.set(new Set([...everything()].filter((i) => i >= Math.min(a, b) && i <= Math.max(a, b))));

  let map: L.Map | undefined;
  let layer: (L.Layer & { _update(): void }) | undefined;
  const spare = document.createElement('canvas');
  const paint: Paint = (canvas, transform, seen, pixel) => {
    const started = performance.now();
    const main = canvas.getContext('2d')!;
    const [all, detail, factoryId, on_] = [slabs(), found(), view.factoryId(), shown()];
    if (!all) return;
    const visible = drawn().filter((d) => d.x1 >= seen.x0 && d.x0 <= seen.x1 && d.y1 >= seen.y0 && d.y0 <= seen.y1);
    const own = (d: Drawn) => factoryId !== null && d.slab !== -1 && all.ownerOf(d.slab) === factoryId;
    const hides = (d: Drawn) => own(d) && filtered() && !!detail && !on_.has(detail.stopOf(d.slab));
    const colours = view.factories() ?? [];
    const [fill, edge] = tone() === 'light' ? ['#dfe5ea', '#263238'] : ['#263238', '#cfd8dc'];
    const alpha = strength() / 100;
    const edged = pixel < 60;
    // The grid: a thin line around each foundation, coming in as an 8 m one grows from 6 to 14 pixels.
    const grid = Math.min(1, Math.max(0, (800 / pixel - 6) / 8)) * 0.55;
    const gridOn = (context: CanvasRenderingContext2D, d: Drawn, colour: string) => {
      if (grid === 0) return;
      const before = context.globalAlpha;
      context.globalAlpha = grid;
      context.strokeStyle = colour;
      context.lineWidth = pixel;
      context.stroke(d.path);
      context.globalAlpha = before;
    };

    if (look() === 'layers') {
      main.setTransform(transform);
      for (const d of visible) {
        if (hides(d) || own(d)) continue;
        const owner = d.slab === -1 ? null : all.ownerOf(d.slab);
        main.globalAlpha = alpha;
        main.fillStyle = (owner && factoryColour(colours, owner)) || fill;
        main.fill(d.path);
      }
    } else {
      spare.width = canvas.width;
      spare.height = canvas.height;
      const back = spare.getContext('2d')!;
      back.setTransform(transform);
      back.fillStyle = fill;
      for (const d of visible) {
        if (own(d)) continue;
        // The thick line is drawn first, so the fill leaves it only around the slab and not between its foundations.
        back.strokeStyle = edge;
        back.lineWidth = 2 * pixel;
        if (look() === 'plan' && edged) back.stroke(d.path);
        back.fill(d.path);
        if (look() === 'plan') gridOn(back, d, edge);
      }
      main.globalAlpha = alpha;
      main.drawImage(spare, 0, 0);
      main.setTransform(transform);
    }
    const colour = (factoryId && factoryColour(colours, factoryId)) || edge;
    for (const d of visible.filter(own)) {
      const ghost = hides(d);
      if (ghost && hidden() === 'gone') continue;
      main.globalAlpha = ghost ? 0.15 : 0.9;
      main.strokeStyle = colour;
      main.lineWidth = 3 * pixel;
      main.stroke(d.path);
      if (ghost) continue;
      main.globalAlpha = look() === 'layers' ? 0.35 : 0.7;
      main.fillStyle = look() === 'layers' ? colour : fill;
      main.fill(d.path);
      if (look() === 'plan') gridOn(main, d, edge);
    }
    untracked(() => took.set(`${visible.length} of ${drawn().length} slabs, drawn in ${Math.round(performance.now() - started)} ms`));
  };
  const attached = signal(false);
  effect(() => {
    // Read here what `paint` uses, so a change of any draws anew.
    [slabs(), drawn(), found(), shown(), look(), strength(), tone(), hidden(), view.factoryId(), filtered()];
    if (!attached() || !map || !layer) return;
    const [visible, target] = [on(), layer];
    untracked(() => {
      if (!visible) target.remove();
      else if (map!.hasLayer(target)) target._update();
      else target.addTo(map!);
    });
  });

  // The factory's own pieces: whole buildings by the height of their feet, belts and pipes cut at the floors shown.
  effect(() => {
    view.buildings.drawn();
    const [world, all, on_, some, ghost, connected] = [
      view.world(), floors(), shown(), filtered(), hidden() === 'ghost', view.connected(),
    ];
    const factory = view.factories()?.find((one) => one.factoryId === view.factoryId());
    if (!world || !factory || !connected || !hasFloors()) return;
    const mine = new Set([...connected, ...factory.machines.map(({ id }) => id)]);
    const shows = (z: number) => on_.has(stopAt(all, z));
    const { shapes } = view.buildings;
    const buildings = [...world.machines, ...world.consumers, ...world.logistics].filter(({ id }) => mine.has(id));
    for (const { id, position } of buildings) {
      const seen = !some || shows(position.z);
      const faint = ghost ? { opacity: 0.12, fillOpacity: 0.05 } : { stroke: false, fill: false };
      const style = seen ? { stroke: true, fill: true, opacity: 1, fillOpacity: 0.75 } : faint;
      shapes.get(id)?.setStyle({ ...style, interactive: seen } as L.PathOptions);
    }
    for (const { id, curve } of world.conveyors) {
      const line = shapes.get(id);
      if (!mine.has(id) || !(line instanceof L.Polyline)) continue;
      if (!some) {
        line.setLatLngs(sampleCurve(curve));
        continue;
      }
      const runs: [number, number][][] = [[]];
      for (const point of sampleCurve3d(curve)) {
        if (shows(point.z)) runs.at(-1)!.push(toMapPoint(point));
        else if (runs.at(-1)!.length) runs.push([]);
      }
      line.setLatLngs(runs.filter((run) => run.length > 1));
    }
  });

  return {
    look, lift, hidden, strength, tone, on, took, floors, hasFloors, shown, filtered, setRange,
    ready: computed(() => slabs() !== null),
    missing: computed(() => data.hasValue() && data.value() === null),
    mixes: computed(() => view.variant() !== 'D'),
    chosen: computed(() => view.factoryId() !== null),
    showAll: () => shown.set(everything()),
    addOrHide: (index: number) => {
      const next = new Set(shown());
      const [low, high] = [Math.min(...next), Math.max(...next)];
      if (!next.delete(index)) {
        next.add(index);
        for (let i = high + 1; i < index; i++) next.add(i);
        for (let i = index + 1; i < low; i++) next.add(i);
      }
      if (next.size) shown.set(next);
    },
    step: (by: number) => {
      const last = floors().length - 1;
      const next = !filtered() ? (by > 0 ? 0 : last) : (by > 0 ? Math.max(...shown()) : Math.min(...shown())) + by;
      if (next >= 0 && next <= last) setRange(next, next);
    },
    attach: (on_: L.Map) => {
      map = on_;
      // Inside the overlay pane: above the map picture, below the canvas with the buildings.
      const pane = map.createPane('foundations', map.getPane('overlayPane'));
      pane.style.zIndex = '50';
      pane.style.pointerEvents = 'none';
      layer = new FoundationsCanvas({ pane: 'foundations', padding: 0.25, paint });
      attached.set(true);
    },
  };
}

@Component({
  selector: 'app-floor-lift-prototype',
  imports: [MatIconModule],
  template: `
    @let f = of();
    @if (f.lift() === 'stepper') {
      <div class="stepper">
        <button type="button" aria-label="A floor down" (click)="f.step(-1)"><mat-icon>keyboard_arrow_down</mat-icon></button>
        <span>{{ label() }}</span>
        <button type="button" aria-label="A floor up" (click)="f.step(1)"><mat-icon>keyboard_arrow_up</mat-icon></button>
        <button type="button" [class.on]="!f.filtered()" (click)="f.showAll()">All</button>
      </div>
    } @else {
      <div class="lift" [class.wide]="f.lift() === 'tab'">
        <button type="button" class="all" [class.on]="!f.filtered()" (click)="f.showAll()">All</button>
        <div class="stops">
          @for (floor of f.floors().slice().reverse(); track floor.index) {
            <button type="button" [attr.data-stop]="floor.index" [class.on]="f.shown().has(floor.index) && (f.mixes() || f.filtered())" (click)="tap($event, floor.index)">
              <b>{{ floor.roof ? 'Roof' : (f.lift() === 'tab' ? 'Floor ' : '') + (floor.index + 1) }}</b>
              <small>{{ (floor.top / 100).toFixed(0) }} m</small>
              @if (f.mixes()) {
                <mat-icon class="more" [class.none]="f.shown().size === 1 && f.shown().has(floor.index)">{{
                  f.shown().has(floor.index) ? 'remove' : 'add'
                }}</mat-icon>
              }
            </button>
          }
        </div>
      </div>
    }
  `,
  styles: `
    :host { display: contents; }
    .lift, .stepper {
      color: var(--mat-sys-on-surface);
      background: color-mix(in srgb, var(--mat-sys-surface-container) 88%, transparent);
      border-radius: 12px;
      user-select: none;
    }
    .lift { display: flex; flex-direction: column; gap: 4px; min-height: 0; max-height: 100%; padding: 6px; }
    .stops { display: grid; gap: 2px; min-height: 0; overflow-y: auto; overscroll-behavior: contain; }
    .stepper { display: flex; align-items: center; gap: 4px; padding: 4px 6px; }
    .stepper span { min-width: 130px; text-align: center; font: var(--mat-sys-body-medium); }
    button {
      display: flex; align-items: center; justify-content: space-between; gap: 8px; min-height: 30px; padding: 2px 8px;
      border: 0; border-radius: 6px; background: transparent; color: inherit; font: var(--mat-sys-body-medium); cursor: pointer;
    }
    .stops button { min-width: 84px; opacity: 0.55; }
    button.on, .stops button.on { background: var(--mat-sys-primary-container); color: var(--mat-sys-on-primary-container); opacity: 1; }
    .all { flex: none; justify-content: center; }
    small { flex: 1; text-align: right; }
    .more {
      flex: none; display: grid; place-content: center; width: 24px; height: 24px; font-size: 18px; border-radius: 50%;
      background: color-mix(in srgb, currentcolor 18%, transparent);
    }
    .more.none { visibility: hidden; }
    @media (pointer: coarse) {
      button { min-height: 38px; }
      .more { width: 32px; height: 32px; }
    }
  `,
})
export class FloorLiftPrototype {
  readonly of = input.required<MapFoundations>();
  protected readonly label = computed(() => {
    const { floors, shown, filtered } = this.of();
    const all = floors();
    if (!filtered()) return `All ${all.filter((floor) => !floor.roof).length} floors`;
    const floor = all[Math.min(...shown())];
    return floor.roof ? 'Roof' : `Floor ${floor.index + 1} · ${Math.round(floor.top / 100)} m`;
  });
  protected tap(event: Event, index: number): void {
    if ((event.target as Element).closest('.more')) this.of().addOrHide(index);
    else this.of().setRange(index, index);
  }
}
