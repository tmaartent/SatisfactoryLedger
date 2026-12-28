import { signal } from '@angular/core';
import * as L from 'leaflet';
import { Area, areaBetween } from '../area/area-model';
import { fromMapPoint } from './map-model';

export class AreaSelection {
  readonly selecting = signal(false);
  readonly drawn = signal<Area | null>(null);
  private map?: L.Map;
  private box: L.Rectangle | null = null;

  constructor(
    private readonly minimumSideCentimetres: number,
    private readonly style: L.PathOptions,
  ) {}

  attach(map: L.Map): void {
    this.map = map;
    const container = map.getContainer();
    let from: L.LatLng | null = null;
    container.addEventListener('pointerdown', (event) => {
      if (!this.selecting() || !event.isPrimary || event.button !== 0) return;
      this.clear();
      from = map.mouseEventToLatLng(event);
      this.box = L.rectangle(L.latLngBounds(from, from), {
        ...this.style,
        interactive: false,
      }).addTo(map);
    });
    container.addEventListener('pointermove', (event) => {
      if (from && event.isPrimary)
        this.box?.setBounds(L.latLngBounds(from, map.mouseEventToLatLng(event)));
    });
    const letGo = (event: PointerEvent) => {
      if (!from || !event.isPrimary) return;
      const area = areaDrawn(from, map.mouseEventToLatLng(event), this.minimumSideCentimetres);
      from = null;
      if (area) this.drawn.set(area);
      else this.clear();
    };
    container.addEventListener('pointerup', letGo);
    container.addEventListener('pointercancel', letGo);
  }

  toggle(): void {
    const on = !this.selecting();
    this.selecting.set(on);
    this.clear();
    if (on) this.map?.dragging.disable();
    else this.map?.dragging.enable();
  }

  clear(): void {
    this.box?.remove();
    this.box = null;
    this.drawn.set(null);
  }
}

export interface AreaDragOptions<K extends string> {
  minimumSideCentimetres: number;
  kindOf: (press: PointerEvent) => K | null;
  style: (kind: K) => L.PathOptions;
  drawn: (kind: K, area: Area) => void;
}

export class AreaDrag<K extends string> {
  private readonly current = signal<K | null>(null);
  readonly drawing = this.current.asReadonly();
  private clickOfTheDragIsDue = false;

  constructor(private readonly options: AreaDragOptions<K>) {}

  choosing(): boolean {
    return this.drawing() !== null || this.clickOfTheDragIsDue;
  }

  letGo(): void {
    this.current.set(null);
  }

  attach(map: L.Map): void {
    let start: L.LatLng | null = null;
    let rectangle: L.Rectangle | null = null;
    let draws: K | null = null;
    map.getContainer().addEventListener(
      'pointerdown',
      (event) => {
        const kind = this.options.kindOf(event);
        if (!kind || event.button !== 0) return;
        this.current.set(kind);
        map.dragging.disable();
      },
      { capture: true },
    );
    map.getContainer().addEventListener('pointerup', () => {
      if (this.drawing()) this.stop(map);
    });
    map.on('mousedown', (event: L.LeafletMouseEvent) => {
      const kind = this.drawing();
      if (!kind) return;
      draws = kind;
      start = event.latlng;
      rectangle = L.rectangle(L.latLngBounds(start, start), {
        ...this.options.style(kind),
        interactive: false,
      }).addTo(map);
    });
    map.on('mousemove', (event: L.LeafletMouseEvent) => {
      if (start && rectangle) rectangle.setBounds(L.latLngBounds(start, event.latlng));
    });
    map.on('mouseup', (event: L.LeafletMouseEvent) => {
      if (!start || !draws) return;
      const area = areaDrawn(start, event.latlng, this.options.minimumSideCentimetres);
      const drew = draws;
      rectangle?.remove();
      [start, rectangle, draws] = [null, null, null];
      this.stop(map);
      if (area) this.options.drawn(drew, area);
    });
  }

  private stop(map: L.Map): void {
    this.current.set(null);
    this.clickOfTheDragIsDue = true;
    setTimeout(() => (this.clickOfTheDragIsDue = false));
    map.dragging.enable();
  }
}

export function ctrlOrCommand(press: PointerEvent): boolean {
  return press.ctrlKey || press.metaKey;
}

function areaDrawn(from: L.LatLng, to: L.LatLng, minimumSideCentimetres: number): Area | null {
  const area = areaBetween(fromMapPoint(from.lat, from.lng), fromMapPoint(to.lat, to.lng));
  return area.x1 - area.x0 >= minimumSideCentimetres && area.y1 - area.y0 >= minimumSideCentimetres
    ? area
    : null;
}
