import * as L from 'leaflet';

export interface TouchLineLook {
  readonly pane: string;
  readonly weight: number;
  readonly className: string;
}

interface Press {
  readonly id: string;
  readonly at: L.LatLng;
}

export class TouchLines {
  private readonly targets = L.layerGroup();
  private readonly idOf = new WeakMap<EventTarget, string>();
  private renderer?: L.Renderer;
  private pressed: Press | null = null;

  constructor(
    private readonly look: TouchLineLook,
    private readonly clicked: (id: string, at: L.LatLng) => void,
  ) {}

  attach(map: L.Map, renderer: L.Renderer | undefined): void {
    this.renderer = renderer;
    this.targets.addTo(map);
    this.chooseThePressedLineWhereverWebKitPutsTheClick(map);
  }

  clear(): void {
    this.targets.clearLayers();
  }

  draw(id: string, points: L.LatLngExpression[]): void {
    const target = L.polyline(points, { ...this.look, renderer: this.renderer, opacity: 0 });
    this.answerFor(id, target).addTo(this.targets);
  }

  answerFor(id: string, line: L.Polyline): L.Polyline {
    return line.on('add', () => {
      const drawn = line.getElement();
      if (drawn) this.idOf.set(drawn, id);
    });
  }

  private chooseThePressedLineWhereverWebKitPutsTheClick(map: L.Map): void {
    map.getContainer().addEventListener(
      'pointerdown',
      (event) => {
        const id = event.target ? this.idOf.get(event.target) : undefined;
        this.pressed = id === undefined ? null : { id, at: map.mouseEventToLatLng(event) };
      },
      { capture: true },
    );
    map.on('click', () => {
      if (this.pressed) this.clicked(this.pressed.id, this.pressed.at);
    });
  }
}
