import { DatePipe, DecimalPipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  effect,
  DestroyRef,
  ElementRef,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
  viewChild,
} from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { NavigationSkipped, Router, RouterLink } from '@angular/router';
import * as L from 'leaflet';
import { filter } from 'rxjs';

import { Api } from '../../api/api';

import { getResourceNodes } from '../../api/fn/catalog/get-resource-nodes';
import { analyseSnapshot } from '../../api/fn/world/analyse-snapshot';
import { getArrangements } from '../../api/fn/world/get-arrangements';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { getWorldMap } from '../../api/fn/world/get-world-map';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { GameIcon } from '../../shared/game-icon';
import { buildingsAndBeltsOnTheMap, Highlight } from './buildings-and-belts-on-the-map';
import { seenPart } from '../seen-part';
import { holdToExtent } from './hold-to-extent';
import { ignoreClicksOn, layerOnTheMap } from './layer-on-the-map';
import { mapView, ViewAsked } from './map-view';
import { MapArt } from './map-art';
import { removeMapWorkingAroundLeafletZoomTimer } from './leaflet-zoom-timer-workaround';
import { HiddenNodes } from './hidden-nodes';
import { pipeRisksOnTheMap } from '../design-risks/pipe-risks-on-the-map';
import { PipeRisksTab } from '../design-risks/pipe-risks-tab';
import { markerColours } from '../rails/rail-layer';
import { railsOnTheMap } from '../rails/rails-on-the-map';
import { trackKeyColours } from '../rails/track-looks';
import { dronesOnTheMap, DronesTabKey } from '../drones/drones-on-the-map';
import { DronesTab } from '../drones/drones-tab';
import { foundationsOf } from '../foundations/foundations';
import { foundationsOnTheMap } from '../foundations/foundations-on-the-map';
import { PathDesignTab } from '../vehicles/path-design-tab';
import { VehiclesTabKey } from '../vehicles/vehicle-choice';
import { vehiclesOnTheMap } from '../vehicles/vehicles-on-the-map';
import { VehiclesTab } from '../vehicles/vehicles-tab';
import { RailDesignTab } from '../rails/rail-design-tab';
import { TrainRisksTab } from '../rails/train-risks-tab';
import { nodeKey, nodeKinds, Purities, shownNodes } from './node-filter';
import { CatalogNames } from '../../shared/catalog-names';
import { perMinute, positionInMetres } from '../../shared/display';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { runSummary } from '../arrangement/run-settings';
import { AreaDrag, AreaSelection, ctrlOrCommand } from './area-selection';
import { Area } from '../area/area-model';
import { factoryColour } from '../area/factory-outlines';
import { buildableText } from '../buildable-text';
import {
  LogisticsFillOnTheMap,
  MachineStatus,
  buildingColour,
  conveyorColours,
  purityColours,
  statusColours,
} from '../piece-colour';
import {
  dragColours,
  buildingsShown,
  iconTag,
  nodeMarkerHtml,
  nodeMarkerSize,
  nodeTakers,
  mapExtent,
  mapArtTiles,
  placesInTheWorld,
  statusLabels,
  toMapPoint,
} from './map-model';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { Explainer } from '../explain/explainer';
import { FindingsSummary } from '../findings-summary';
import { ShownStatus } from '../shown-status';
import { WhatItHolds } from '../what-it-holds';
import { loaded } from '../../shared/loaded';
import { SuppliedPlace, supplyColours, supplyOnTheMap } from './supply-on-the-map';
import { PowerPrototype } from '../power/power-prototype';
import { variantOf } from '../power/power-prototype-data';

const GridStep = 1000;
const GridExtent = { from: -5000, to: 5000 };
const MinZoomWithoutMapPicture = -4;
const SmallestAreaSideCentimetres = 200;

@Component({
  selector: 'app-map-page',
  imports: [
    FormsModule,
    RouterLink,
    GameIcon,
    DatePipe,
    DecimalPipe,
    PipeRisksTab,
    RailDesignTab,
    PathDesignTab,
    TrainRisksTab,
    DronesTab,
    VehiclesTab,
    PowerPrototype,
    FindingsSummary,
    WhatItHolds,
    SidebarTab,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
  ],
  templateUrl: './map-page.html',
  styleUrl: './map-page.scss',
})
export class MapPage {
  private readonly api = inject(Api);
  private readonly names = inject(CatalogNames);
  private readonly router = inject(Router);
  private readonly explainer = inject(Explainer);

  readonly id = input<string>();
  private readonly snapshotParams = computed(() => {
    const id = this.id();
    return id ? { id } : undefined;
  });
  readonly focus = input<string>();
  // PROTOTYPE (#565)
  readonly variant = input<string>();
  private readonly powerLayer = viewChild(PowerPrototype);
  protected readonly powerInFront = computed(() => this.powerLayer()?.inFront() ?? false);
  /** What the open tab is about, when its layer is on: the other lines stand back. Any other tab shows everything. */
  private readonly inFront = computed(() => {
    if (!this.id() || this.sidebar.collapsed()) return null;
    switch (this.openTab()) {
      case 'power': return this.powerInFront() ? 'power' : null;
      case 'trains': case 'rail-design': return this.rails.shown() ? 'rails' : null;
      case 'vehicles': case 'path-design': return this.vehicles.shown() ? 'vehicles' : null;
      case 'drones': return this.drones.shown() ? 'drones' : null;
      case 'unknown': return 'supply';
      default: return null;
    }
  });
  /** The tabs that hide the rest instead: Factories, Arrangements, Pipe design and Resource nodes. */
  protected readonly only = computed((): 'buildings' | 'pipes' | 'nothing' | 'supply' | null => {
    if (!this.id() || this.sidebar.collapsed()) return null;
    switch (this.openTab()) {
      case 'factories': case 'arrangements': return 'buildings';
      case 'pipe-design': return 'pipes';
      case 'nodes': return 'nothing';
      case 'unused': case 'unknown': return 'supply';
      default: return null;
    }
  });
  private readonly markOnly = effect(() => {
    const container = this.powerMap()?.getContainer();
    const only = this.only();
    const unknown = this.openTab() === 'unknown';
    if (!container) return;
    // Unknown supply fades the lines instead, since most of its places are stations.
    if (only && !unknown) container.dataset['only'] = only;
    else delete container.dataset['only'];
  });
  private readonly markInFront = effect(() => {
    const container = this.powerMap()?.getContainer();
    const front = this.inFront();
    if (!container) return;
    if (front) container.dataset['front'] = front;
    else delete container.dataset['front'];
  });
  protected readonly powerVariant = computed(() => variantOf(this.variant()));
  protected readonly powerMap = signal<L.Map | undefined>(undefined);
  protected readonly fitPower = (bounds: L.LatLngBounds) => this.view.highlight({ bounds, margin: 48, maxZoom: 0 });

  protected readonly snapshot = resource({
    params: () => this.snapshotParams(),
    loader: ({ params }) => this.api.invoke(getSnapshot, params),
  });
  protected readonly world = resource({
    params: () => this.snapshotParams(),
    loader: ({ params }) => this.api.invoke(getWorldMap, params),
  });
  protected readonly analysis = resource({
    params: () => this.snapshotParams(),
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => this.api.invoke$Response(analyseSnapshot, params), abortSignal),
  });
  protected readonly nodes = resource({ loader: () => this.api.invoke(getResourceNodes) });
  protected readonly mapArt = inject(MapArt).art;
  protected readonly factories = resource({
    params: () => this.snapshotParams(),
    loader: ({ params }) => this.api.invoke(traceFactories, params),
  });
  protected readonly arrangements = resource({
    params: () => {
      const world = loaded(this.snapshot)?.sessionName;
      return world ? { world } : undefined;
    },
    loader: ({ params }) => this.api.invoke(getArrangements, params),
  });
  protected readonly runSummary = runSummary;
  private readonly container = viewChild.required<ElementRef<HTMLElement>>('map');
  private readonly view = mapView({
    link: () => this.linkedBuildable(),
    highlight: () => this.buildings.highlighted(),
    everything: () => this.everythingInTheWorld(),
    seen: seenPart(() => this.container().nativeElement),
    uncover: () => this.sidebar.lowerTheSheet(),
    size: () => {
      const { clientWidth: width, clientHeight: height } = this.container().nativeElement;
      return { width, height };
    },
  });
  protected readonly pipeRisks = pipeRisksOnTheMap(
    () => this.snapshotParams(),
    () => this.openTab(),
    this.world,
    (className) => this.names.building(className),
  );
  protected readonly rails = railsOnTheMap(
    () => this.snapshotParams(),
    () => loaded(this.world)?.rails,
    () => this.openTab(),
    this.view,
  );
  protected readonly vehicles = vehiclesOnTheMap(
    () => this.snapshotParams(),
    () => loaded(this.world),
    () => this.openTab(),
    (item) => this.names.item(item),
    () => loaded(this.analysis)?.truckStations,
    this.view,
    () => this.sidebar.show(VehiclesTabKey),
  );
  protected readonly drones = dronesOnTheMap(
    () => this.snapshotParams(),
    () => this.openTab(),
    this.view,
    () => this.sidebar.show(DronesTabKey),
  );
  protected readonly foundations = foundationsOf(() => this.snapshotParams());
  private readonly foundationsLayer = foundationsOnTheMap(this.foundations);
  protected readonly trackKeyColours = trackKeyColours;
  protected readonly markerColours = markerColours;

  readonly factory = input<string>();
  protected readonly factoryId = linkedSignal(() => this.factory() ?? null);
  protected readonly hiddenNodes = inject(HiddenNodes);
  protected readonly nodeKinds = computed(() =>
    nodeKinds(loaded(this.nodes) ?? [], (resource) => this.names.item(resource)),
  );
  protected readonly purities = Purities;
  protected readonly nodeKey = nodeKey;
  protected readonly pointer = signal<string>('');
  protected readonly legendOpen = signal(false);
  private readonly areaDrag = new AreaDrag<'3d' | 'arrangement'>({
    minimumSideCentimetres: SmallestAreaSideCentimetres,
    kindOf: (press) => {
      if (!this.id()) return null;
      if (press.shiftKey) return '3d';
      return ctrlOrCommand(press) ? 'arrangement' : null;
    },
    style: (kind) => ({ color: dragColours[kind], weight: 2, fillOpacity: 0.1 }),
    drawn: (kind, area) => this.open(kind === 'arrangement' ? 'arrangement' : 'area', area),
  });
  protected readonly drawing = this.areaDrag.drawing;
  protected readonly selection = new AreaSelection(SmallestAreaSideCentimetres, {
    color: '#ffeb3b',
    weight: 2,
    fillOpacity: 0.1,
  });

  private readonly says = computed(() =>
    buildableText(
      {
        analysis: loaded(this.analysis),
        truckStations: loaded(this.world)?.truckStations ?? [],
        factories: loaded(this.factories) ?? [],
      },
      this.names,
    ),
  );
  protected readonly conveyorColours = conveyorColours;
  protected readonly buildingKeyColours = {
    provider: buildingColour('provider', undefined, 'map'),
    logistics: LogisticsFillOnTheMap,
    consumer: buildingColour('consumer', undefined, 'map'),
  };
  protected readonly shownStatus = signal<ShownStatus | null>(null);
  private readonly highlight = computed((): Highlight | null => {
    const shown = buildingsShown(loaded(this.analysis), this.shownStatus());
    if (shown) return { of: 'status', pieces: shown };
    const factory = loaded(this.factories)?.find((trace) => trace.factoryId === this.factoryId());
    return factory
      ? {
          of: 'factory',
          factoryId: factory.factoryId,
          pieces: new Set(factory.machines.map((machine) => machine.id)),
        }
      : null;
  });
  private readonly buildings = buildingsAndBeltsOnTheMap({
    snapshot: () => this.snapshotParams(),
    world: () => loaded(this.world),
    says: this.says,
    highlight: this.highlight,
    platformsAreOnTheRailLayer: () => this.rails.showsPlatforms(),
    only: () => this.only(),
    explainable: (machine) => this.explainer.explainable(machine),
    explain: (machine) => this.explainer.explain(machine, this.id()!),
    highlightFactory: (factoryId) => {
      this.shownStatus.set(null);
      this.factoryId.set(factoryId);
    },
    openFactory: (factoryId) =>
      void this.router.navigate(['/snapshots', this.id(), 'factories', factoryId]),
  });
  protected readonly factoryOptions = computed(() => {
    const factories = loaded(this.factories) ?? [];
    return factories
      .map((factory) => ({ ...factory, colour: factoryColour(factories, factory.factoryId) }))
      .sort((one, other) => one.name.localeCompare(other.name));
  });

  protected readonly legend = (
    ['none', 'starved', 'outputBlocked', 'noRecipe', 'unknown'] satisfies MachineStatus[]
  ).map((status) => ({
    status,
    label: statusLabels[status],
    colour: statusColours[status],
  }));
  protected readonly problem = problemMessage;
  protected readonly loaded = loaded;

  private map?: L.Map;
  private readonly nodeLayer = L.layerGroup();
  private readonly artLayer = L.layerGroup();
  private readonly focusLayer = L.layerGroup();
  private readonly sidebar = inject(SidebarTabs);
  private readonly openTab = computed(() => this.sidebar.current()?.key);
  private readonly showsNodes = computed(
    () => !this.id() || this.openTab() === 'nodes',
  );
  private readonly nodesShown = computed(() =>
    this.showsNodes() ? shownNodes(loaded(this.nodes) ?? [], this.hiddenNodes.hidden()) : [],
  );
  private readonly everythingInTheWorld = computed((): ViewAsked | null => {
    if (!this.id()) {
      const nodes = this.nodesShown();
      return nodes.length > 0
        ? { bounds: L.latLngBounds(nodes.map((node) => toMapPoint(node.position))), margin: 24 }
        : null;
    }
    const world = loaded(this.world);
    const places = world ? placesInTheWorld(world) : [];
    return places.length > 0 ? { bounds: L.latLngBounds(places), margin: 24 } : null;
  });
  private readonly linkedPoint = linkedSignal<
    { snapshot?: string; piece?: string; place: [number, number] | null },
    [number, number] | null
  >({
    source: () => {
      const world = loaded(this.world);
      const piece = this.focus();
      const place = piece ? (world ? this.buildings : this.pipeRisks).placeOf(piece) : null;
      return { snapshot: this.id(), piece, place };
    },
    computation: ({ snapshot, piece, place }, before) =>
      before?.value && before.source.snapshot === snapshot && before.source.piece === piece
        ? before.value
        : place,
  });
  private readonly linkClickedAgain = toSignal(
    this.router.events.pipe(filter((event) => event instanceof NavigationSkipped)),
  );
  private readonly linkedBuildable = computed((): ViewAsked | null => {
    this.linkClickedAgain();
    const point = this.linkedPoint();
    return point ? { bounds: L.latLngBounds([point, point]), margin: 0, maxZoom: 1 } : null;
  });
  private readonly ownLayer = layerOnTheMap({
    draws: [
      () => this.drawNodes(),
      () => this.drawMapArt(),
      (map) => this.holdToMapArt(map),
      () => this.markLinkedBuildable(),
    ],
  });

  constructor() {
    afterNextRender(() => this.createMap());
    inject(DestroyRef).onDestroy(() => {
      if (this.map) removeMapWorkingAroundLeafletZoomTimer(this.map);
    });
  }

  private createMap(): void {
    const map = L.map(this.container().nativeElement, {
      crs: L.CRS.Simple,
      preferCanvas: true,
      minZoom: MinZoomWithoutMapPicture,
      boxZoom: false,
      maxZoom: 3,
      zoomSnap: 0.25,
      maxBoundsViscosity: 1,
      attributionControl: false,
    });
    this.map = map;
    map.on('resize', () => this.holdToMapArt(map));
    ignoreClicksOn(map, () => this.areaDrag.choosing() || this.selection.selecting());
    map.on('click', () => {
      this.factoryId.set(null);
      this.shownStatus.set(null);
    });
    const sizeNodes = (zoom = map.getZoom()) =>
      this.container().nativeElement.style.setProperty('--node-size', `${nodeMarkerSize(zoom)}px`);
    map.on('zoomanim', (event: L.ZoomAnimEvent) => sizeNodes(event.zoom));
    map.on('zoom', () => sizeNodes());
    this.artLayer.addTo(map);
    this.gridLayer().addTo(map);
    this.nodeLayer.addTo(map);
    this.buildings.attach(map);
    this.foundationsLayer.attach(map);
    this.pipeRisks.attach(map);
    this.focusLayer.addTo(map);
    this.supplyLayer.attach(map);
    this.vehicles.attach(map);
    this.rails.attach(map);
    this.drones.attach(map);
    map.setView([0, 0], -3);
    sizeNodes();
    this.areaDrag.attach(map);
    this.selection.attach(map);
    map.on('mousemove', (event: L.LeafletMouseEvent) =>
      this.pointer.set(
        positionInMetres({ x: event.latlng.lng * 100, y: -event.latlng.lat * 100, z: 0 }).replace(
          /, 0 m$/,
          ' m',
        ),
      ),
    );
    this.view.attach(map);
    this.powerMap.set(map);
    this.ownLayer.attach(map);
  }

  private drawMapArt(): void {
    const art = loaded(this.mapArt) ?? null;
    this.artLayer.clearLayers();
    for (const tile of mapArtTiles(art))
      L.imageOverlay(tile.url, tile.bounds, { interactive: false }).addTo(this.artLayer);
  }

  private holdToMapArt(map: L.Map): void {
    const extent = mapExtent(loaded(this.mapArt) ?? null, loaded(this.world) ?? null);
    holdToExtent(map, extent, MinZoomWithoutMapPicture);
  }

  protected toggleFactory(factoryId: string): void {
    this.shownStatus.set(null);
    this.factoryId.update((highlighted) => (highlighted === factoryId ? null : factoryId));
  }

  protected showStatus(status: ShownStatus | null): void {
    this.factoryId.set(null);
    this.shownStatus.set(status);
  }

  protected openSelected(page: 'area' | 'arrangement'): void {
    const area = this.selection.drawn();
    if (!area) return;
    this.selection.toggle();
    this.open(page, area);
  }

  private open(page: 'area' | 'arrangement', area: Area): void {
    void this.router.navigate(['/snapshots', this.id(), page], { queryParams: area });
  }

  private gridLayer(): L.LayerGroup {
    const grid = L.layerGroup();
    const style: L.PolylineOptions = {
      color: '#ffffff',
      opacity: 0.08,
      weight: 1,
      interactive: false,
    };
    for (let metres = GridExtent.from; metres <= GridExtent.to; metres += GridStep) {
      L.polyline(
        [
          [GridExtent.from, metres],
          [GridExtent.to, metres],
        ],
        style,
      ).addTo(grid);
      L.polyline(
        [
          [metres, GridExtent.from],
          [metres, GridExtent.to],
        ],
        style,
      ).addTo(grid);
    }
    return grid;
  }

  protected readonly unusedSupply = computed(() =>
    [...(loaded(this.analysis)?.unusedSupply ?? [])].sort(
      (a, b) => b.offered - b.delivered - (a.offered - a.delivered),
    ),
  );
  protected readonly unknownSupply = computed(() => loaded(this.analysis)?.unknownSupply ?? []);
  // PROTOTYPE (#565)
  protected readonly supplyTab = computed(() => (this.only() === 'supply' ? this.openTab() : null));
  protected readonly supplyColours = supplyColours;
  private readonly suppliedPlaces = computed((): SuppliedPlace[] => {
    const named = (className: string) => `<b>${this.names.building(className)}</b>`;
    if (this.supplyTab() === 'unused')
      return this.unusedSupply().flatMap((s) => {
        const rate = s.offered - s.delivered;
        // Less than 0.1% is noise, as in BR-A12.
        if (!s.position || rate < 0.001 * s.offered) return [];
        return [{ id: s.id, item: s.item, icon: this.names.icon(s.item), rate, left: rate / s.offered, colour: supplyColours.left, position: s.position,
          says: `${named(s.className)}<br>${this.names.item(s.item)} · ${perMinute(rate)} left<br>gives ${perMinute(s.delivered)} of ${perMinute(s.offered)}` }];
      });
    if (this.supplyTab() === 'unknown')
      return this.unknownSupply().flatMap((s) => {
        const [most, ...others] = this.deliveries(s.delivered).sort((a, b) => b.rate - a.rate);
        if (!s.position || !most) return [];
        const colour = s.confirmed ? supplyColours.confirmed : s.stockMinutes === null ? supplyColours.assumed : supplyColours.short;
        const stock = s.stockMinutes === null ? 'Its stock isn\'t known' : `Stock lasts ${Math.round(s.stockMinutes)} min`;
        return [{ id: s.id, item: most.item, icon: this.names.icon(most.item), rate: most.rate, left: null, colour, position: s.position,
          says: `${named(s.className)}<br>${[most, ...others].map((d) => `${this.names.item(d.item)} · ${perMinute(d.rate)}`).join('<br>')}<br>${stock}` }];
      });
    return [];
  });
  private readonly supplyLayer = supplyOnTheMap({
    places: this.suppliedPlaces,
    rateText: perMinute,
    choose: (focus) => void this.router.navigate([], { queryParams: { focus }, queryParamsHandling: 'merge' }),
  });
  protected readonly perMinute = perMinute;

  protected deliveries(delivered: Record<string, number>): { item: string; rate: number }[] {
    return Object.entries(delivered)
      .map(([item, rate]) => ({ item, rate }))
      .sort((a, b) => b.rate - a.rate);
  }

  protected recipeName(recipe: string): string {
    return this.names.recipe(recipe);
  }

  protected buildingName(className: string): string {
    return this.names.building(className);
  }

  protected itemName(item: string): string {
    return this.names.item(item);
  }

  protected nodeKindLabel(resource: string, purity: string, count: number): string {
    return `${purity.charAt(0).toUpperCase() + purity.slice(1)} ${this.names.item(resource)} · ${count} ${count === 1 ? 'node' : 'nodes'}`;
  }

  protected resourceIcon(resource: string): string | null {
    return this.names.icon(resource);
  }

  protected purityColour(purity: string): string {
    return purityColours[purity];
  }

  protected hideAllNodes(): void {
    this.hiddenNodes.hideAll(
      this.nodeKinds().flatMap((kind) => Purities.map((purity) => nodeKey(kind.resource, purity))),
    );
  }

  private drawNodes(): void {
    const nodes = this.nodesShown();
    const takers = nodeTakers(loaded(this.world)?.providers ?? []);

    this.nodeLayer.clearLayers();
    for (const node of nodes) {
      const purity = purityColours[node.purity] ?? '#bdbdbd';
      const icon = this.names.icon(node.resource);
      const marker = icon
        ? L.marker(toMapPoint(node.position), {
            icon: L.divIcon({
              html: nodeMarkerHtml(icon, purity),
              className: '',
              iconSize: [0, 0],
              iconAnchor: [0, 0],
            }),
          })
        : L.circleMarker(toMapPoint(node.position), {
            radius: 5,
            color: purity,
            weight: 1.5,
            dashArray: '3 3',
            fill: false,
          });
      const taker = takers.get(node.name);
      const standing = !this.id()
        ? ''
        : taker
          ? ` · ${iconTag(this.names.icon(taker.className))}${this.names.building(taker.className)} on it`
          : ' · free';
      marker
        .bindTooltip(
          `${node.purity.charAt(0).toUpperCase() + node.purity.slice(1)} node · ${iconTag(icon)}${this.names.item(node.resource)}${standing}` +
            `<br>${positionInMetres(node.position)}`,
        )
        .addTo(this.nodeLayer);
    }
  }

  private markLinkedBuildable(): void {
    const id = this.focus();
    const point = this.linkedPoint();
    const mapIsIn = loaded(this.world) !== undefined;
    if (!id) return;

    this.focusLayer.clearLayers();
    if (!point) return;

    L.circleMarker(point, {
      radius: 22,
      color: '#ffeb3b',
      weight: 3,
      fill: false,
      interactive: false,
    }).addTo(this.focusLayer);
    if (mapIsIn) this.buildings.openTooltip(id, point);
  }
}
