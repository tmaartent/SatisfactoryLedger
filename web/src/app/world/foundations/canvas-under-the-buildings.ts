import * as L from 'leaflet';

const Pane = 'foundations';
const AboveThePictureBelowTheBuildings = '50';
const DrawnBeyondTheView = 0.25;

export interface SeenOnTheMap {
  readonly x0: number;
  readonly y0: number;
  readonly x1: number;
  readonly y1: number;
  readonly centimetresPerPixel: number;
}

export type Paint = (context: CanvasRenderingContext2D, seen: SeenOnTheMap) => void;

export class CanvasUnderTheBuildings extends L.Layer {
  private readonly canvas = L.DomUtil.create('canvas', 'leaflet-zoom-animated');
  private shownOn?: L.Map;
  private seen?: SeenOnTheMap;
  private drawnAt = { corner: L.latLng(0, 0), zoom: 0 };

  constructor(
    private readonly paint: Paint,
    opacity: number,
  ) {
    super();
    L.Util.setOptions(this, { pane: Pane });
    this.canvas.style.opacity = `${opacity}`;
  }

  static createPane(map: L.Map): void {
    const { style } = map.createPane(Pane, map.getPane('overlayPane'));
    style.zIndex = AboveThePictureBelowTheBuildings;
    style.pointerEvents = 'none';
  }

  static showPane(map: L.Map, shown: boolean): void {
    const pane = map.getPane(Pane);
    if (pane) pane.style.display = shown ? '' : 'none';
  }

  override onAdd(map: L.Map): this {
    this.shownOn = map;
    this.getPane()?.append(this.canvas);
    this.redraw();
    return this;
  }

  override onRemove(): this {
    this.canvas.remove();
    this.shownOn = undefined;
    return this;
  }

  override getEvents(): Record<string, L.LeafletEventHandlerFn> {
    const follow = ({ center, zoom }: Pick<L.ZoomAnimEvent, 'center' | 'zoom'>) =>
      this.scaleTo(center, zoom);
    return {
      moveend: () => this.redraw(),
      zoom: () => {
        if (this.shownOn)
          follow({ center: this.shownOn.getCenter(), zoom: this.shownOn.getZoom() });
      },
      zoomanim: (event: L.LeafletEvent & Partial<L.ZoomAnimEvent>) => {
        const { center, zoom } = event;
        if (center && zoom !== undefined) follow({ center, zoom });
      },
    };
  }

  redraw(): void {
    const map = this.shownOn;
    const context = this.canvas.getContext('2d');
    if (!map || !context) return;
    const beyond = map.getSize().multiplyBy(DrawnBeyondTheView).round();
    const size = map.getSize().add(beyond.multiplyBy(2));
    const corner = map.containerPointToLayerPoint(beyond.multiplyBy(-1)).round();
    const zoom = map.getZoom();
    this.drawnAt = { corner: map.layerPointToLatLng(corner), zoom };
    L.DomUtil.setPosition(this.canvas, corner);

    const screen = window.devicePixelRatio;
    this.canvas.width = size.x * screen;
    this.canvas.height = size.y * screen;
    this.canvas.style.width = `${size.x}px`;
    this.canvas.style.height = `${size.y}px`;

    const pixelsPerCentimetre = map.getZoomScale(zoom, 0) / 100;
    const { x, y } = map.project(this.drawnAt.corner, zoom);
    const scale = screen * pixelsPerCentimetre;
    context.setTransform(scale, 0, 0, scale, -screen * x, -screen * y);
    this.seen = {
      x0: x / pixelsPerCentimetre,
      y0: y / pixelsPerCentimetre,
      x1: (x + size.x) / pixelsPerCentimetre,
      y1: (y + size.y) / pixelsPerCentimetre,
      centimetresPerPixel: 1 / pixelsPerCentimetre,
    };
    this.paint(context, this.seen);
  }

  paintOnTop(paint: Paint): void {
    const context = this.canvas.getContext('2d');
    if (this.shownOn && this.seen && context) paint(context, this.seen);
  }

  private scaleTo(center: L.LatLng, zoom: number): void {
    const map = this.shownOn;
    if (!map) return;
    const corner = map
      .project(this.drawnAt.corner, zoom)
      .subtract(map.project(center, zoom))
      .add(map.getSize().divideBy(2))
      .add(map.containerPointToLayerPoint([0, 0]));
    L.DomUtil.setTransform(this.canvas, corner, map.getZoomScale(zoom, this.drawnAt.zoom));
  }
}
