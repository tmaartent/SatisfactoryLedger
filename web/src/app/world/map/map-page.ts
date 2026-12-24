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
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Router, RouterLink } from '@angular/router';
import * as L from 'leaflet';

import { Api } from '../../api/api';

import { getResourceNodes } from '../../api/fn/catalog/get-resource-nodes';
import { analyseSnapshot } from '../../api/fn/world/analyse-snapshot';
import { getArrangements } from '../../api/fn/world/get-arrangements';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { getWorldMap } from '../../api/fn/world/get-world-map';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { BottleneckFinding } from '../../api/models/bottleneck-finding';
import { FootprintDocument } from '../../api/models/footprint-document';
import { MapConveyor } from '../../api/models/map-conveyor';
import { PositionDocument } from '../../api/models/position-document';
import { GameIcon } from '../../shared/game-icon';
import { buildingShape } from './building-shape';
import { seenPart } from '../seen-part';
import { holdToExtent } from './hold-to-extent';
import { MapArt } from './map-art';
import { removeMapWorkingAroundLeafletZoomTimer } from './leaflet-zoom-timer-workaround';
import { HiddenNodes } from './hidden-nodes';
import { pipeRisksOnTheMap } from '../design-risks/pipe-risks-on-the-map';
import { PipeDesignTab } from '../design-risks/pipe-design-tab';
import { markerColours } from '../rails/rail-layer';
import { railsOnTheMap } from '../rails/rails-on-the-map';
import { trackKeyColours } from '../rails/track-looks';
import { pathDesign } from '../vehicles/path-design';
import { VehiclesTabKey } from '../vehicles/vehicle-choice';
import { truckStationLines } from '../vehicles/vehicle-path-facts';
import { vehiclesOnTheMap } from '../vehicles/vehicles-on-the-map';
import { VehiclesTab } from '../vehicles/vehicles-tab';
import { railDesign } from '../rails/rail-design';
import { DesignRisksTab } from '../risks/design-risks-tab';
import { ChosenRisk } from '../risks/chosen-risk';
import { TrainsTab } from '../rails/trains-tab';
import { nodeKey, nodeKinds, Purities, shownNodes } from './node-filter';
import { CatalogNames } from '../../shared/catalog-names';
import { perMinute, percent, positionInMetres } from '../../shared/display';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { runSummary } from '../arrangement/run-settings';
import { AreaDrag, AreaSelection, ctrlOrCommand } from './area-selection';
import { Area } from '../area/area-model';
import { OutlinedFactory, factoryColour, machineOwners } from '../area/factory-outlines';
import { linkTo } from '../area/see-in-3d';
import {
  MachineStatus,
  buildingStyle,
  conveyorColours,
  describeContents,
  dragColours,
  describeRefuelling,
  refuellingFindings,
  RefuellingFinding,
  describePipeFlow,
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
  machineStatuses,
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
    PipeDesignTab,
    DesignRisksTab,
    ChosenRisk,
    TrainsTab,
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
    (bounds, margin, maxZoom) => this.fitVisible(bounds, margin, maxZoom),
  );
  protected readonly vehicles = vehiclesOnTheMap(
    () => this.snapshotParams(),
    () => loaded(this.world),
    () => this.openTab(),
    (item) => this.names.item(item),
    (bounds, margin, maxZoom) => this.fitVisible(bounds, margin, maxZoom),
    () => this.sidebar.show(VehiclesTabKey),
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

  private readonly statuses = computed(() => machineStatuses(loaded(this.analysis)?.machines));
  private readonly generatorFindings = computed(
    () =>
      new Map(
        (loaded(this.analysis)?.generators ?? []).map((generator) => [generator.id, generator]),
      ),
  );
  private readonly utilisations = computed(
    () =>
      new Map(
        (loaded(this.analysis)?.machines ?? []).map((machine) => [machine.id, machine.utilisation]),
      ),
  );
  private readonly machineFindings = computed(
    () => new Map((loaded(this.analysis)?.machines ?? []).map((machine) => [machine.id, machine])),
  );
  private readonly truckStations = computed(
    () =>
      new Map((loaded(this.world)?.truckStations ?? []).map((station) => [station.id, station])),
  );
  private readonly refuelled = computed(() => refuellingFindings(loaded(this.analysis)));
  private readonly pipeFlows = computed(
    () => new Map((loaded(this.analysis)?.pipeFlows ?? []).map((flow) => [flow.id, flow])),
  );
  protected readonly headLiftColour = conveyorColours.headLift;
  private readonly bottlenecks = computed(
    () =>
      new Map(
        (loaded(this.analysis)?.bottlenecks ?? []).map((bottleneck) => [bottleneck.id, bottleneck]),
      ),
  );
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
  private readonly owners = computed(() => machineOwners(loaded(this.factories) ?? []));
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
  protected readonly railDesign = railDesign;
  protected readonly pathDesign = pathDesign;

  private readonly container = viewChild.required<ElementRef<HTMLElement>>('map');
  private readonly seen = seenPart(() => this.container().nativeElement);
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
  private fitted = false;
  private readonly sidebar = inject(SidebarTabs);
  private readonly openTab = computed(() => this.sidebar.current()?.key);
  private readonly showsNodes = computed(
    () => !this.id() || this.openTab() === 'nodes' || this.openTab() === 'arrangements',
  );
  private lastZoomedTo: { bounds: L.LatLngBounds; margin: number; maxZoom?: number } | null = null;
  private zoomStartedByThePage = false;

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
    effect(() => this.openOnEverythingInTheWorld());
    effect(() => this.fitToHighlighted());
    effect(() => this.focusOnBuildable());
    effect(() => {
      this.seen();
      untracked(() => this.fitAgain());
    });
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
    this.map.on('dragstart', () => (this.lastZoomedTo = null));
    this.map.on('zoomstart', () => {
      if (!this.zoomStartedByThePage) this.lastZoomedTo = null;
    });
    this.map.on('moveend', () => (this.zoomStartedByThePage = false));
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
    this.openOnEverythingInTheWorld();
    this.focusOnBuildable();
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
    if (!this.map) return;
    const extent = mapExtent(loaded(this.mapArt) ?? null, loaded(this.world) ?? null);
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
    const statuses = this.statuses();
    const utilisations = this.utilisations();
    const findings = this.machineFindings();
    const highlighted = this.highlighted();
    const owners = this.owners();
    if (!this.map) return;

    this.machineLayer.clearLayers();
    for (const machine of machines) {
      const status: MachineStatus = statuses.get(machine.id) ?? 'unknown';
      const inFactory = highlighted?.has(machine.id) ?? false;
      const owner = owners.get(machine.id)?.owner;
      const utilisation = utilisations.get(machine.id);
      const finding = findings.get(machine.id);
      const explains = !owner && finding !== undefined && this.explainer.explainable(finding);
      const style = buildingStyle(
        statusColours[status],
        owner?.colour,
        highlighted ? inFactory : null,
      );
      const shape = this.shape(machine.position, machine.yaw, machine.className, style)
        .bindTooltip(
          `${this.icon(machine.className)}<b>${this.names.building(machine.className)}</b> · ${this.names.recipe(machine.recipe)}<br>` +
            `${statusLabels[status]}${utilisation !== undefined ? ` · ${percent(utilisation)}` : ''}<br>` +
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

  private openOnEverythingInTheWorld(): void {
    const world = loaded(this.world);
    if (!this.map || !world || this.fitted) return;

    const places = placesInTheWorld(world);
    if (places.length === 0) return;
    this.fitVisible(L.latLngBounds(places), 24);
    this.fitted = true;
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
    const bottlenecks = this.bottlenecks();
    const flows = this.pipeFlows();
    if (!this.map) return;

    this.conveyorLayer.clearLayers();
    for (const conveyor of conveyors) {
      const bottleneck = bottlenecks.get(conveyor.id);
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
      const carries = this.contents(conveyor.contents);
      const modelFlow = flows.get(conveyor.id);
      line.bindTooltip(
        (bottleneck
          ? `<b>Bottleneck</b> · ${this.icon(conveyor.className)}${this.names.building(conveyor.className)}<br>` +
            `carries ${perMinute(bottleneck.flow)} of ${perMinute(bottleneck.capacity)}, ${perMinute(bottleneck.offeredMore)} more offered`
          : `${this.icon(conveyor.className)}<b>${this.names.building(conveyor.className)}</b>`) +
          (carries ? `<br>${conveyor.kind === 'pipe' ? 'In it (m³)' : 'On it'}: ${carries}` : '') +
          (modelFlow
            ? `<br>In the model: ${describePipeFlow(modelFlow, (item) => this.names.item(item))}`
            : '') +
          (headLift ? `<br>${headLift.sentence}` : ''),
      );
      const trouble = this.troublePopup(conveyor, bottleneck);
      if (trouble) line.bindPopup(trouble).on('popupopen', () => line.closeTooltip());
      line.addTo(this.conveyorLayer);
      this.shapes.set(conveyor.id, line);
    }
  }

  private troublePopup(conveyor: MapConveyor, bottleneck?: BottleneckFinding): HTMLElement | null {
    if (!bottleneck && conveyor.looseEnds === 0) return null;
    const popup = document.createElement('div');
    popup.innerHTML = [
      `${this.icon(conveyor.className)}<b>${this.names.building(conveyor.className)}</b>`,
      ...(bottleneck
        ? [
            `<b>Bottleneck</b>: carries ${perMinute(bottleneck.flow)} of ${perMinute(bottleneck.capacity)}, ` +
              `${perMinute(bottleneck.offeredMore)} more offered`,
          ]
        : []),
      ...(conveyor.looseEnds > 0
        ? [`<b>${conveyor.looseEnds === 1 ? 'One end' : 'Both ends'} connected to nothing</b>`]
        : []),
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
    const refuelled = this.refuelled();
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
            this.stationLines(provider.id, refuelled.get(provider.id)) +
            positionInMetres(provider.position),
        );
      this.shapes.set(provider.id, shape);
    }
  }

  private drawLogisticsAndConsumers(): void {
    const world = loaded(this.world);
    const generators = this.generatorFindings();
    const refuelled = this.refuelled();
    const platformTooltipsOnTheRailLayer = this.rails.showsPlatforms();
    if (!this.map) return;

    this.otherLayer.clearLayers();
    const owners = this.owners();
    const highlighted = this.highlighted();
    const consumerColour = '#ab47bc';
    const style = (consumer: boolean): L.PathOptions => ({
      color: consumer ? consumerColour : '#78909c',
      weight: 1,
      fillColor: consumer ? consumerColour : '#546e7a',
      fillOpacity: 0.5,
    });
    for (const [buildings, consumer] of [
      [world?.logistics ?? [], false],
      [world?.consumers ?? [], true],
    ] as const) {
      for (const building of buildings) {
        const generator = consumer ? generators.get(building.id) : undefined;
        const colour = generator ? statusColours[generator.limit] : undefined;
        const owner = owners.get(building.id)?.owner;
        const shape = this.shape(
          building.position,
          building.yaw,
          building.className,
          colour || owner || highlighted
            ? buildingStyle(
                colour ?? consumerColour,
                owner?.colour,
                highlighted ? highlighted.has(building.id) : null,
              )
            : style(consumer),
          2,
        ).addTo(this.otherLayer);
        if (!(platformTooltipsOnTheRailLayer && trainPlatform(building.className)))
          shape.bindTooltip(
            `${this.icon(building.className)}<b>${this.names.building(building.className)}</b><br>` +
              (generator
                ? `Burns ${this.icon(generator.fuel)}${this.names.item(generator.fuel)} · ${statusLabels[generator.limit]} · ${percent(generator.utilisation)}<br>` +
                  this.limitLine(generator)
                : '') +
              this.stationLines(building.id, refuelled.get(building.id)) +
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

  private stationLines(id: string, port: RefuellingFinding | undefined): string {
    const station = this.truckStations().get(id);
    if (!station) return this.refuellingLine(port);
    const itemName = (item: string) => this.names.item(item);
    return [
      ...(station.name ? [station.name] : []),
      ...truckStationLines(station, itemName, port && describeRefuelling(port, itemName)),
    ]
      .map((line) => `${escapeHtml(line)}<br>`)
      .join('');
  }

  private refuellingLine(port: RefuellingFinding | undefined): string {
    return port
      ? `${escapeHtml(describeRefuelling(port, (item) => this.names.item(item)))}<br>`
      : '';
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
    const nodes = this.showsNodes()
      ? shownNodes(loaded(this.nodes) ?? [], this.hiddenNodes.hidden())
      : [];
    const takers = nodeTakers(loaded(this.world)?.providers ?? []);
    if (!this.map) return;

    this.nodeLayer.clearLayers();
    if (!this.id() && !this.fitted && nodes.length > 0) {
      this.fitVisible(L.latLngBounds(nodes.map((node) => toMapPoint(node.position))), 24);
      this.fitted = true;
    }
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

  private fitToHighlighted(): void {
    const highlighted = this.highlighted();
    const world = loaded(this.world);
    if (!this.map) return;

    this.shownLayer.clearLayers();
    if (!highlighted) this.lastZoomedTo = null;
    if (!highlighted || !world) return;
    const points = [
      ...[...world.machines, ...world.consumers]
        .filter((building) => highlighted.has(building.id))
        .map((building) => toMapPoint(building.position)),
      ...world.conveyors
        .filter((conveyor) => highlighted.has(conveyor.id))
        .map((conveyor) => locate(world, conveyor.id))
        .filter((point) => point !== null),
    ];
    if (this.shownStatus()) {
      for (const point of points)
        L.circleMarker(point, {
          radius: 12,
          color: '#ffeb3b',
          weight: 2,
          fill: false,
          interactive: false,
        }).addTo(this.shownLayer);
    }
    if (points.length > 0) this.fitVisible(L.latLngBounds(points), 48, 1);
  }

  private fitVisible(bounds: L.LatLngBounds, margin: number, maxZoom?: number): void {
    if (!this.map) return;
    const covered = this.coveredSides();
    this.lastZoomedTo = { bounds, margin, maxZoom };
    this.endAFlingWithItsMoveendBeforeThePageZooms(this.map);
    const leafletDropsANewViewWhileZooming = this.map._animatingZoom;
    if (leafletDropsANewViewWhileZooming) {
      this.map.once('moveend', () => this.fitAgain());
      return;
    }
    this.zoomStartedByThePage = true;
    this.map.fitBounds(bounds, {
      paddingTopLeft: [margin + covered.left, margin + covered.top],
      paddingBottomRight: [margin + covered.right, margin + covered.bottom],
      maxZoom,
    });
  }

  private coveredSides(): { top: number; right: number; bottom: number; left: number } {
    const seen = untracked(this.seen);
    const { clientWidth: width, clientHeight: height } = this.container().nativeElement;
    if (seen.right <= seen.left || seen.bottom <= seen.top)
      return { top: 0, right: 0, bottom: 0, left: 0 };
    return {
      top: seen.top,
      right: width - seen.right,
      bottom: height - seen.bottom,
      left: seen.left,
    };
  }

  private endAFlingWithItsMoveendBeforeThePageZooms(map: L.Map): void {
    map._stop();
  }

  private fitAgain(): void {
    if (!this.map) return;
    if (!this.lastZoomedTo) {
      this.map.invalidateSize();
      return;
    }
    this.map.invalidateSize({ pan: false });
    const { bounds, margin, maxZoom } = this.lastZoomedTo;
    this.fitVisible(bounds, margin, maxZoom);
  }

  private focusOnBuildable(): void {
    const world = loaded(this.world);
    const id = this.focus();
    if (!this.map || !world || !id) return;

    const point = locate(world, id);
    this.focusLayer.clearLayers();
    if (!point) return;

    L.circleMarker(point, {
      radius: 22,
      color: '#ffeb3b',
      weight: 3,
      fill: false,
      interactive: false,
    }).addTo(this.focusLayer);
    this.fitVisible(L.latLngBounds([point, point]), 0, 1);
    this.fitted = true;
    this.shapes.get(id)?.openTooltip(point);
  }
}

const TrainPlatforms = new Set([
  'Build_TrainDockingStation_C',
  'Build_TrainDockingStationLiquid_C',
]);

function trainPlatform(className: string): boolean {
  return TrainPlatforms.has(className);
}
