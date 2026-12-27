import { DatePipe, DecimalPipe } from '@angular/common';
import {
  afterNextRender,
  Component,
  computed,
  DestroyRef,
  effect,
  ElementRef,
  inject,
  input,
  linkedSignal,
  resource,
  signal,
  untracked,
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
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapConveyor } from '../../api/models/map-conveyor';
import { PositionDocument } from '../../api/models/position-document';
import { GameIcon } from '../../shared/game-icon';
import { buildingShape } from './building-shape';
import { seenPart } from '../seen-part';
import { holdToExtent } from './hold-to-extent';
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
import { OutlinedFactory, factoryColour } from '../area/factory-outlines';
import { BuildingText, ConveyorText, buildableText } from '../buildable-text';
import { linkTo } from '../area/see-in-3d';
import {
  MachineStatus,
  buildingStyle,
  conveyorColours,
  describeContents,
  dragColours,
  headLiftLook,
  escapeHtml,
  locate,
  buildingsShown,
  iconTag,
  nodeMarkerHtml,
  nodeMarkerSize,
  nodeTakers,
  mapExtent,
  mapArtTiles,
  placesInTheWorld,
  purityColours,
  sampleCurve,
  statusColours,
  statusLabels,
  toMapPoint,
} from './map-model';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { Explainer, HeldBackMachine } from '../explain/explainer';
import { LimitFacts, limitText } from '../limit-text';
import { FindingsSummary } from '../findings-summary';
import { ShownStatus } from '../shown-status';
import { WhatItHolds } from '../what-it-holds';
import { loaded } from '../../shared/loaded';
import { touchScreen } from '../../shared/touch-screen';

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
    highlight: () => this.highlightedView(),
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
    () => this.choosesAnArea(),
  );
  protected readonly drones = dronesOnTheMap(
    () => this.snapshotParams(),
    () => this.openTab(),
    this.view,
    () => this.sidebar.show(DronesTabKey),
    () => this.choosesAnArea(),
  );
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
  private readonly choosesAnArea = () => !!this.drawing() || this.selection.selecting();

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
  protected readonly headLiftColour = conveyorColours.headLift;
  private readonly footprints = computed(
    () =>
      new Map(
        (loaded(this.world)?.footprints ?? []).map((footprint): [string, FootprintDocument] => [
          footprint.id,
          footprint,
        ]),
      ),
  );
  private readonly factoryMachines = computed(() => {
    const factory = loaded(this.factories)?.find((trace) => trace.factoryId === this.factoryId());
    return factory ? new Set(factory.machines.map((machine) => machine.id)) : null;
  });
  protected readonly shownStatus = signal<ShownStatus | null>(null);
  private readonly tapped = signal<string | null>(null);
  private readonly highlighted = computed(
    () => buildingsShown(loaded(this.analysis), this.shownStatus()) ?? this.factoryMachines(),
  );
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
  private readonly machineLayer = L.layerGroup();
  private readonly conveyorLayer = L.layerGroup();
  private readonly providerLayer = L.layerGroup();
  private readonly otherLayer = L.layerGroup();
  private readonly nodeLayer = L.layerGroup();
  private readonly artLayer = L.layerGroup();
  private readonly focusLayer = L.layerGroup();
  private readonly shownLayer = L.layerGroup();
  private readonly shapes = new Map<string, L.Path>();
  private readonly sidebar = inject(SidebarTabs);
  private readonly openTab = computed(() => this.sidebar.current()?.key);
  private readonly showsNodes = computed(
    () => !this.id() || this.openTab() === 'nodes' || this.openTab() === 'arrangements',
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
  private readonly highlightedPoints = computed(() => {
    const highlighted = this.highlighted();
    const world = loaded(this.world);
    if (!highlighted || !world) return [];
    return [
      ...[...world.machines, ...world.consumers]
        .filter((building) => highlighted.has(building.id))
        .map((building) => toMapPoint(building.position)),
      ...world.conveyors
        .filter((conveyor) => highlighted.has(conveyor.id))
        .map((conveyor) => locate(world, conveyor.id))
        .filter((point) => point !== null),
    ];
  });
  private readonly highlightedView = computed((): ViewAsked | null => {
    const points = this.highlightedPoints();
    return points.length > 0 ? { bounds: L.latLngBounds(points), margin: 48, maxZoom: 1 } : null;
  });
  private readonly linkedPoint = linkedSignal<
    { snapshot?: string; piece?: string; place: [number, number] | null },
    [number, number] | null
  >({
    source: () => {
      const world = loaded(this.world);
      const piece = this.focus();
      const place = !piece ? null : world ? locate(world, piece) : this.pipeRisks.placeOf(piece);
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

  constructor() {
    afterNextRender(() => this.createMap());
    inject(DestroyRef).onDestroy(() => {
      if (this.map) removeMapWorkingAroundLeafletZoomTimer(this.map);
    });

    effect(() => this.keepingItsTooltipOpen(() => this.drawConveyors()));
    effect(() => this.keepingItsTooltipOpen(() => this.drawMachines()));
    effect(() => this.keepingItsTooltipOpen(() => this.drawProviders()));
    effect(() => this.keepingItsTooltipOpen(() => this.drawLogisticsAndConsumers()));
    effect(() => this.drawNodes());
    effect(() => this.drawMapArt());
    effect(() => this.holdToMapArt());
    effect(() => this.ringShown());
    effect(() => this.markLinkedBuildable());
  }

  private createMap(): void {
    this.map = L.map(this.container().nativeElement, {
      crs: L.CRS.Simple,
      preferCanvas: true,
      minZoom: MinZoomWithoutMapPicture,
      boxZoom: false,
      maxZoom: 3,
      zoomSnap: 0.25,
      maxBoundsViscosity: 1,
      attributionControl: false,
    });
    this.map.on('resize', () => this.holdToMapArt());
    this.map.on('click', () => {
      if (this.choosesAnArea()) return;
      this.tapped.set(null);
      this.factoryId.set(null);
      this.shownStatus.set(null);
    });
    const sizeNodes = (zoom = this.map!.getZoom()) =>
      this.container().nativeElement.style.setProperty('--node-size', `${nodeMarkerSize(zoom)}px`);
    this.map.on('zoomanim', (event: L.ZoomAnimEvent) => sizeNodes(event.zoom));
    this.map.on('zoom', () => sizeNodes());
    this.artLayer.addTo(this.map);
    this.gridLayer().addTo(this.map);
    this.nodeLayer.addTo(this.map);
    this.otherLayer.addTo(this.map);
    this.conveyorLayer.addTo(this.map);
    this.providerLayer.addTo(this.map);
    this.machineLayer.addTo(this.map);
    this.shownLayer.addTo(this.map);
    this.pipeRisks.attach(this.map);
    this.focusLayer.addTo(this.map);
    this.vehicles.attach(this.map);
    this.rails.attach(this.map);
    this.drones.attach(this.map);
    this.map.setView([0, 0], -3);
    sizeNodes();
    this.areaDrag.attach(this.map);
    this.selection.attach(this.map);
    this.map.on('mousemove', (event: L.LeafletMouseEvent) =>
      this.pointer.set(
        positionInMetres({ x: event.latlng.lng * 100, y: -event.latlng.lat * 100, z: 0 }).replace(
          /, 0 m$/,
          ' m',
        ),
      ),
    );
    this.drawConveyors();
    this.drawMachines();
    this.drawProviders();
    this.drawLogisticsAndConsumers();
    this.drawNodes();
    this.drawMapArt();
    this.view.attach(this.map);
    this.markLinkedBuildable();
  }

  private drawMapArt(): void {
    const art = loaded(this.mapArt) ?? null;
    if (!this.map) return;

    this.artLayer.clearLayers();
    for (const tile of mapArtTiles(art))
      L.imageOverlay(tile.url, tile.bounds, { interactive: false }).addTo(this.artLayer);
    this.holdToMapArt();
  }

  private holdToMapArt(): void {
    const extent = mapExtent(loaded(this.mapArt) ?? null, loaded(this.world) ?? null);
    if (!this.map) return;
    holdToExtent(this.map, extent, MinZoomWithoutMapPicture);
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

  private shape(
    position: PositionDocument,
    yaw: number,
    className: string,
    style: L.PathOptions,
    dot = 4,
  ): L.Path {
    return buildingShape({ className, position, yaw }, this.footprints(), style, dot);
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

  private drawMachines(): void {
    const machines = loaded(this.world)?.machines ?? [];
    const says = this.says();
    const highlighted = this.highlighted();
    if (!this.map) return;

    this.machineLayer.clearLayers();
    for (const machine of machines) {
      const it = says.building({ id: machine.id, kind: 'machine' });
      const { finding } = it;
      const status: MachineStatus = finding?.limit ?? 'unknown';
      const inFactory = highlighted?.has(machine.id) ?? false;
      const owner = it.owner?.owner;
      const explains = !owner && finding !== undefined && this.explainer.explainable(finding);
      const style = buildingStyle(
        statusColours[status],
        owner?.colour,
        highlighted ? inFactory : null,
      );
      const shape = this.shape(machine.position, machine.yaw, machine.className, style)
        .bindTooltip(
          `${this.icon(machine.className)}<b>${this.names.building(machine.className)}</b> · ${this.names.recipe(machine.recipe)}<br>` +
            `${it.status}<br>` +
            (finding ? this.limitLine(finding) : '') +
            (machine.inputContents ? `In: ${this.contents(machine.inputContents)}<br>` : '') +
            (machine.outputContents ? `Out: ${this.contents(machine.outputContents)}<br>` : '') +
            this.factoryLine(owner) +
            (explains ? 'Click to explain why<br>' : '') +
            positionInMetres(machine.position),
        )
        .addTo(this.machineLayer);
      this.opensFactory(shape, machine.id, owner);
      this.reopenTapped(machine.id, shape, owner);
      if (explains && finding)
        this.explainsWhy(shape, {
          className: machine.className,
          recipe: machine.recipe,
          limit: finding.limit,
        });
      this.shapes.set(machine.id, shape);
    }
  }

  private keepingItsTooltipOpen(redraw: () => void): void {
    const open = [...this.shapes].find(([, shape]) => shape.getTooltip()?.isOpen());
    const at = open?.[1].getTooltip()?.getLatLng();
    redraw();
    const redrawn = open && this.shapes.get(open[0]);
    if (at && redrawn && redrawn !== open[1] && !redrawn.getTooltip()?.isOpen())
      redrawn.openTooltip(at);
  }

  private drawConveyors(): void {
    const conveyors = loaded(this.world)?.conveyors ?? [];
    const says = this.says();
    if (!this.map) return;

    this.conveyorLayer.clearLayers();
    for (const conveyor of conveyors) {
      const it = says.conveyor(conveyor);
      const bottleneck = it.bottleneck;
      const headLift = conveyor.headLift ? headLiftLook(conveyor.headLift) : null;
      const short = headLift?.shortOfHeadLift === true;
      const colour = bottleneck
        ? conveyorColours.bottleneck
        : (headLift?.colour ?? conveyorColours[conveyor.kind]);
      const line = L.polyline(sampleCurve(conveyor.curve), {
        color: colour,
        weight: bottleneck ? 4 : short ? 3.5 : conveyor.kind === 'pipe' ? 2.5 : 1.5,
        opacity: bottleneck || short ? 1 : 0.6,
      });
      line.bindTooltip(
        (bottleneck
          ? `<b>${bottleneck.title}</b> · ${this.icon(conveyor.className)}${this.names.building(conveyor.className)}<br>` +
            bottleneck.carries
          : `${this.icon(conveyor.className)}<b>${this.names.building(conveyor.className)}</b>`) +
          (it.contents ? `<br>${it.contents.label}: ${this.contents(it.contents.contents)}` : '') +
          (it.inTheModel ? `<br>${it.inTheModel.label}: ${it.inTheModel.text}` : '') +
          (it.headLift ? `<br>${it.headLift}` : ''),
      );
      const trouble = this.troublePopup(conveyor, it);
      if (trouble) line.bindPopup(trouble).on('popupopen', () => line.closeTooltip());
      line.addTo(this.conveyorLayer);
      this.shapes.set(conveyor.id, line);
    }
  }

  private troublePopup(conveyor: MapConveyor, says: ConveyorText): HTMLElement | null {
    if (!says.bottleneck && !says.looseEnds) return null;
    const popup = document.createElement('div');
    popup.innerHTML = [
      `${this.icon(conveyor.className)}<b>${this.names.building(conveyor.className)}</b>`,
      ...(says.bottleneck ? [`<b>${says.bottleneck.title}</b>: ${says.bottleneck.carries}`] : []),
      ...(says.looseEnds ? [`<b>${says.looseEnds}</b>`] : []),
    ].join('<br>');
    const snapshot = this.id();
    const link = snapshot && linkTo({ snapshot, conveyor });
    if (link) {
      const target = this.router.createUrlTree(link.route, { queryParams: link.query });
      const anchor = document.createElement('a');
      anchor.className = 'see-in-3d';
      anchor.textContent = 'See in 3D';
      anchor.href = this.router.serializeUrl(target);
      anchor.addEventListener('click', (event) => {
        if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
        event.preventDefault();
        void this.router.navigateByUrl(target);
      });
      popup.append(anchor);
    }
    return popup;
  }

  private drawProviders(): void {
    const providers = loaded(this.world)?.providers ?? [];
    const says = this.says();
    const platformTooltipsOnTheRailLayer = this.rails.showsPlatforms();
    if (!this.map) return;

    this.providerLayer.clearLayers();
    for (const provider of providers) {
      const shape = this.shape(
        provider.position,
        provider.yaw,
        provider.className,
        {
          color: provider.purity ? purityColours[provider.purity] : '#42a5f5',
          weight: 2,
          fillColor: '#42a5f5',
          fillOpacity: 0.6,
        },
        5,
      ).addTo(this.providerLayer);
      if (!(platformTooltipsOnTheRailLayer && trainPlatform(provider.className)))
        shape.bindTooltip(
          `${this.icon(provider.className)}<b>${this.names.building(provider.className)}</b>` +
            (provider.resource
              ? ` · ${this.icon(provider.resource)}${this.names.item(provider.resource)}`
              : '') +
            (provider.purity ? ` · ${provider.purity}` : '') +
            '<br>' +
            this.stationLines(says.building({ id: provider.id, kind: 'provider' })) +
            positionInMetres(provider.position),
        );
      this.shapes.set(provider.id, shape);
    }
  }

  private drawLogisticsAndConsumers(): void {
    const world = loaded(this.world);
    const says = this.says();
    const platformTooltipsOnTheRailLayer = this.rails.showsPlatforms();
    if (!this.map) return;

    this.otherLayer.clearLayers();
    const highlighted = this.highlighted();
    const consumerColour = '#ab47bc';
    const logisticsColour = '#78909c';
    const style = (consumer: boolean): L.PathOptions => ({
      color: consumer ? consumerColour : logisticsColour,
      weight: 1,
      fillColor: consumer ? consumerColour : '#546e7a',
      fillOpacity: 0.5,
    });
    for (const [buildings, consumer] of [
      [world?.logistics ?? [], false],
      [world?.consumers ?? [], true],
    ] as const) {
      for (const building of buildings) {
        const it = says.building({ id: building.id, kind: consumer ? 'consumer' : 'logistics' });
        const generator = consumer && it.burns !== null ? it.finding : undefined;
        const colour = generator ? statusColours[generator.limit] : undefined;
        const owner = it.owner?.owner;
        const shape = this.shape(
          building.position,
          building.yaw,
          building.className,
          colour || owner || highlighted
            ? buildingStyle(
                colour ?? (consumer ? consumerColour : logisticsColour),
                owner?.colour,
                highlighted ? highlighted.has(building.id) : null,
              )
            : style(consumer),
          2,
        ).addTo(this.otherLayer);
        if (!(platformTooltipsOnTheRailLayer && trainPlatform(building.className)))
          shape.bindTooltip(
            `${this.icon(building.className)}<b>${this.names.building(building.className)}</b><br>` +
              (generator && it.burns
                ? `Burns ${this.icon(it.burns)}${this.names.item(it.burns)} · ${it.status}<br>` +
                  this.limitLine(generator)
                : '') +
              this.stationLines(it) +
              (building.contents ? `Holds: ${this.contents(building.contents)}<br>` : '') +
              this.factoryLine(owner) +
              positionInMetres(building.position),
          );
        this.opensFactory(shape, building.id, owner);
        this.reopenTapped(building.id, shape, owner);
        this.shapes.set(building.id, shape);
      }
    }
  }

  private stationLines({ station, inTheModel }: BuildingText): string {
    return [...station, ...(inTheModel ? [inTheModel.text] : [])]
      .map((line) => `${escapeHtml(line)}<br>`)
      .join('');
  }

  private factoryLine(owner: OutlinedFactory | undefined): string {
    const open = touchScreen() ? 'tap again to open' : 'click to open';
    return owner ? `Factory <b>${escapeHtml(owner.name)}</b> · ${open}<br>` : '';
  }

  private opensFactory(shape: L.Path, id: string, owner: OutlinedFactory | undefined): void {
    if (!owner) return;
    shape.on('click', (event: L.LeafletMouseEvent) => {
      if (this.choosesAnArea()) return;
      L.DomEvent.stopPropagation(event);
      if (touchScreen() && (this.tapped() !== id || this.factoryId() !== owner.factoryId)) {
        this.shownStatus.set(null);
        this.factoryId.set(owner.factoryId);
        this.tapped.set(id);
        this.openLabel(shape, owner);
        return;
      }
      this.openFactory(owner);
    });
  }

  private reopenTapped(id: string, shape: L.Path, owner: OutlinedFactory | undefined): void {
    if (owner && untracked(this.tapped) === id) this.openLabel(shape, owner);
  }

  private openLabel(shape: L.Path, owner: OutlinedFactory): void {
    shape.openTooltip();
    const label = shape.getTooltip()?.getElement();
    if (!label) return;
    label.style.pointerEvents = 'auto';
    label.onclick = (event) => {
      event.stopPropagation();
      this.openFactory(owner);
    };
  }

  private openFactory(owner: OutlinedFactory): void {
    void this.router.navigate(['/snapshots', this.id(), 'factories', owner.factoryId]);
  }

  private explainsWhy(shape: L.Path, machine: HeldBackMachine): void {
    shape.on('click', (event: L.LeafletMouseEvent) => {
      if (this.choosesAnArea()) return;
      L.DomEvent.stopPropagation(event);
      this.explainer.explain(machine, this.id()!);
    });
  }

  private limitLine(finding: LimitFacts): string {
    const text = limitText(finding, (item) => this.names.item(item));
    return text ? `${text}<br>` : '';
  }

  private icon(className: string | null | undefined): string {
    return iconTag(this.names.icon(className));
  }

  private contents(contents: Record<string, number> | null | undefined): string {
    return describeContents(contents, (item) => this.names.item(item));
  }

  protected readonly unusedSupply = computed(() =>
    [...(loaded(this.analysis)?.unusedSupply ?? [])].sort(
      (a, b) => b.offered - b.delivered - (a.offered - a.delivered),
    ),
  );
  protected readonly unknownSupply = computed(() => loaded(this.analysis)?.unknownSupply ?? []);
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
    if (!this.map) return;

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
          ? ` · ${this.icon(taker.className)}${this.names.building(taker.className)} on it`
          : ' · free';
      marker
        .bindTooltip(
          `${node.purity.charAt(0).toUpperCase() + node.purity.slice(1)} node · ${iconTag(icon)}${this.names.item(node.resource)}${standing}` +
            `<br>${positionInMetres(node.position)}`,
        )
        .addTo(this.nodeLayer);
    }
  }

  private ringShown(): void {
    const points = this.shownStatus() ? this.highlightedPoints() : [];
    if (!this.map) return;

    this.shownLayer.clearLayers();
    for (const point of points)
      L.circleMarker(point, {
        radius: 12,
        color: '#ffeb3b',
        weight: 2,
        fill: false,
        interactive: false,
      }).addTo(this.shownLayer);
  }

  private markLinkedBuildable(): void {
    const id = this.focus();
    const point = this.linkedPoint();
    const mapIsIn = loaded(this.world) !== undefined;
    if (!this.map || !id) return;

    this.focusLayer.clearLayers();
    if (!point) return;

    L.circleMarker(point, {
      radius: 22,
      color: '#ffeb3b',
      weight: 3,
      fill: false,
      interactive: false,
    }).addTo(this.focusLayer);
    if (mapIsIn) this.shapes.get(id)?.openTooltip(point);
  }
}

const TrainPlatforms = new Set([
  'Build_TrainDockingStation_C',
  'Build_TrainDockingStationLiquid_C',
]);

function trainPlatform(className: string): boolean {
  return TrainPlatforms.has(className);
}
