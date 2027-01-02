import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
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
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTooltipModule } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import * as L from 'leaflet';

import { Api } from '../../api/api';
import { getArrangement } from '../../api/fn/world/get-arrangement';
import { getArrangementMachines } from '../../api/fn/world/get-arrangement-machines';
import { ArrangedMachineResponse } from '../../api/models/arranged-machine-response';
import { getArrangements } from '../../api/fn/world/get-arrangements';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { getWorldMap } from '../../api/fn/world/get-world-map';
import { requestArrangement } from '../../api/fn/world/request-arrangement';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { ArrangementSummary } from '../../api/models/arrangement-summary';
import { WorldPoint } from '../../api/models/world-point';
import { WorldRectangle } from '../../api/models/world-rectangle';
import { followedAnswer } from '../../shared/followed-answer';
import { problemMessage } from '../../shared/problem';
import { factoryColour, machineOwners } from '../area/factory-outlines';
import { ArrangementDeletion } from './arrangement-deletion';
import { BeltFloor3d } from './belt-floor-3d';
import { CatalogNames } from '../../shared/catalog-names';
import { previewFactory } from '../../api/fn/world/preview-factory';
import { MapConveyor } from '../../api/models/map-conveyor';
import { AreaDrag, AreaSelection, ctrlOrCommand } from '../map/area-selection';
import { buildingShape } from '../map/building-shape';
import { holdToExtent } from '../map/hold-to-extent';
import { MapArt } from '../map/map-art';
import { removeMapWorkingAroundLeafletAnimations } from '../map/leaflet-animations-workaround';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { BeltFloor, beltFloor } from './belt-floor';
import { RunPicker } from './run-picker';
import {
  dragColours,
  footprintShapes,
  mapArtTiles,
  mapExtent,
  sampleCurve,
  toMapPoint,
  escapeHtml,
} from '../map/map-model';
import {
  beltLevels,
  shownLevels,
  beltLine,
  mapBounds,
  placedMachines,
  relatedFactories,
  spotNames,
  pickedAlone,
  areaFromQuery,
  PickedConnections,
  relationsOf,
  lineGroups,
  lineItems,
  linesToLabel,
  AreaFactory,
  arrangedFactories,
  factoriesInArea,
  stationClasses,
} from './arrangement-model';
import {
  SolverTime,
  ceilingHeights,
  ceilingMetres,
  foundations,
  metres,
  solverTime,
  solverTimeOf,
} from './run-settings';
import { loaded } from '../../shared/loaded';

const LeastZoomWithoutMapArt = -4;
const SmallestAreaSideCentimetres = 1000;

const areaStyle: L.PathOptions = { color: dragColours.arrangement, weight: 2, fillOpacity: 0.05 };
const exclusionStyle: L.PathOptions = {
  color: '#ef5350',
  weight: 2,
  dashArray: '4 4',
  fillColor: '#ef5350',
  fillOpacity: 0.25,
};
const invisibleWidePointingTarget: L.PolylineOptions = { opacity: 0, weight: 10 };
const serverDefault = null;

@Component({
  selector: 'app-arrangement-page',
  imports: [
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatButtonToggleModule,
    MatCheckboxModule,
    MatFormFieldModule,
    MatIconModule,
    MatInputModule,
    MatProgressBarModule,
    MatSlideToggleModule,
    MatTooltipModule,
    BeltFloor3d,
    RunPicker,
    SidebarTab,
  ],
  templateUrl: './arrangement-page.html',
  styleUrl: './arrangement-page.scss',
})
export class ArrangementPage {
  readonly id = input.required<string>();
  readonly run = input<string>();
  readonly x0 = input<string>();
  readonly y0 = input<string>();
  readonly x1 = input<string>();
  readonly y1 = input<string>();
  private readonly dragged = computed(() =>
    areaFromQuery(this.x0(), this.y0(), this.x1(), this.y1()),
  );

  private readonly api = inject(Api);
  protected readonly problem = problemMessage;
  protected readonly loaded = loaded;

  protected readonly plotWidth = signal(6);
  protected readonly plotDepth = signal(6);
  protected readonly roadX = signal(4);
  protected readonly roadY = signal(4);
  protected readonly ceiling = signal(8);
  protected readonly footprints = signal(false);
  protected readonly supplyLines = signal(false);
  protected readonly solverTime = signal<SolverTime>('balanced');
  protected readonly area = linkedSignal<WorldRectangle | null>(() => this.dragged());
  protected readonly exclusions = signal<WorldRectangle[]>([]);
  private readonly areaDrag = new AreaDrag<'area' | 'exclusion'>({
    minimumSideCentimetres: SmallestAreaSideCentimetres,
    kindOf: (press) => {
      if (!this.canSelect()) return null;
      if (press.shiftKey) return 'area';
      return ctrlOrCommand(press) && this.area() ? 'exclusion' : null;
    },
    style: (kind) => (kind === 'area' ? areaStyle : exclusionStyle),
    drawn: (kind, area) => this.use(kind, area),
  });
  protected readonly drawing = this.areaDrag.drawing;
  protected readonly selection = new AreaSelection(SmallestAreaSideCentimetres, areaStyle);

  protected useSelected(as: 'area' | 'exclusion'): void {
    const area = this.selection.drawn();
    if (!area) return;
    this.use(as, area);
    this.selection.clear();
  }

  private use(as: 'area' | 'exclusion', area: WorldRectangle): void {
    if (as === 'area') this.area.set(area);
    else this.exclusions.update((exclusions) => [...exclusions, area]);
  }

  protected reset(): void {
    this.areaDrag.letGo();
    this.selected.set(null);
    this.area.set(null);
    this.exclusions.set([]);
  }

  protected readonly view = signal<'map' | '3d'>('map');

  protected readonly hasBelts = computed(() => (this.arrangement.latest()?.belts.length ?? 0) > 0);

  protected readonly shows3d = computed(() => this.view() === '3d' && this.hasBelts());

  protected showView(view: 'map' | '3d'): void {
    this.view.set(view);
    if (view === '3d') this.sidebar.showBeside3d('levels');
  }

  protected readonly allLevels = computed(() => beltLevels(this.arrangement.latest()?.belts ?? []));

  protected readonly ticked = linkedSignal(() => this.allLevels());

  protected readonly levels = computed(() => shownLevels(this.allLevels(), this.ticked()));

  protected readonly showMachines = signal(true);

  protected readonly emptyPicks: ReadonlySet<string> = new Set();

  protected tick(level: number, on: boolean): void {
    this.ticked.update((ticked) =>
      on ? [...ticked, level] : ticked.filter((other) => other !== level),
    );
  }

  protected async delete(run: ArrangementSummary): Promise<void> {
    const requested = new Date(run.requestedAt).toLocaleString();
    if (await this.deletion.confirmAndDelete({ id: run.id, requested })) this.runs.reload();
  }
  protected readonly requesting = signal(false);
  protected readonly requestError = signal<string | null>(null);

  protected readonly snapshot = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getSnapshot, params),
  });
  protected readonly world = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getWorldMap, params),
  });
  private readonly factories = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(traceFactories, params),
  });
  protected readonly runs = followedAnswer({
    params: () => {
      const world = loaded(this.snapshot)?.sessionName;
      return world ? { world } : undefined;
    },
    ask: (params) => this.api.invoke$Response(getArrangements, params),
    isUnfinished: (runs) => runs.some(({ status }) => status === 'pending'),
  });

  protected readonly selected = linkedSignal(
    () => this.run() ?? (this.dragged() ? null : (this.runs.latest()?.[0]?.id ?? null)),
  );
  private readonly selectedRun = computed(
    () => this.runs.latest()?.find((run) => run.id === this.selected()) ?? null,
    { equal: (a, b) => a?.id === b?.id },
  );
  protected readonly canSelect = computed(() => this.selected() === null);
  protected readonly arrangement = followedAnswer({
    params: () => {
      const id = this.selected();
      return id ? { id } : undefined;
    },
    ask: (params) => this.api.invoke$Response(getArrangement, params),
    isUnfinished: ({ summary }) => summary.status === 'pending',
  });

  protected readonly busy = computed(() => {
    const shown = this.arrangement.latest();
    if (shown) return shown.summary.status === 'pending';
    return this.selected() !== null && this.arrangement.failed() === null;
  });

  protected readonly machines = resource({
    params: () => {
      const summary = this.arrangement.latest()?.summary;
      return summary?.status === 'ready' ? { id: summary.id } : undefined;
    },
    loader: ({ params }) => this.api.invoke(getArrangementMachines, params),
  });

  private readonly connectedParts = resource({
    params: () => {
      const running = (this.arrangement.latest()?.factories.length ?? 0) > 0;
      const picked = [...this.focused()];
      if (running || picked.length === 0) return undefined;
      const traces = loaded(this.factories) ?? [];
      const factories = picked
        .map((factoryId) => ({
          factoryId,
          machines:
            traces.find((trace) => trace.factoryId === factoryId)?.machines.map((m) => m.id) ?? [],
        }))
        .filter((factory) => factory.machines.length > 0);
      return factories.length > 0 ? { id: this.id(), factories } : undefined;
    },
    loader: async ({ params }) =>
      new Map<string, PickedConnections>(
        await Promise.all(
          params.factories.map(async (factory): Promise<[string, PickedConnections]> => {
            const preview = await this.api.invoke(previewFactory, {
              id: params.id,
              body: { machines: factory.machines },
            });
            return [
              factory.factoryId,
              {
                supplies: new Set(preview.supplies),
                handovers: new Map(
                  preview.inputs
                    .filter((input) => input.outside)
                    .map((input): [string, string[]] => [input.outside!.id, input.items]),
                ),
              },
            ];
          }),
        ),
      ),
  });

  private readonly names = inject(CatalogNames);
  private readonly deletion = inject(ArrangementDeletion);
  private readonly sidebar = inject(SidebarTabs);
  protected readonly colourOf = computed(() => {
    const traces = loaded(this.factories) ?? [];
    return (factoryId: string) => factoryColour(traces, factoryId);
  });

  protected readonly ownerOf = computed(() => {
    const owners = machineOwners(loaded(this.factories) ?? []);
    return (machine: string) => owners.get(machine)?.owner;
  });
  protected readonly focused = signal<ReadonlySet<string>>(new Set());

  protected toggleFocus(factoryId: string): void {
    this.focused.update((focused) => pickedAlone(focused, factoryId));
  }

  protected pickFromList(factory: AreaFactory): void {
    this.toggleFocus(factory.factoryId);
    if (!this.map || !this.focused().has(factory.factoryId)) return;
    this.sidebar.closeWhereItCovers();
    this.map.fitBounds(L.latLngBounds(mapBounds(factory.bounds)), {
      padding: [48, 48],
      maxZoom: this.map.getZoom(),
    });
  }

  protected readonly areaFactories = computed<AreaFactory[]>(() => {
    const arrangement = this.arrangement.latest();
    if (arrangement && this.selected()) return arrangedFactories(arrangement.factories);
    const world = loaded(this.world);
    const owners = machineOwners(loaded(this.factories) ?? []);
    return factoriesInArea(
      [...(world?.machines ?? []), ...(world?.consumers ?? [])],
      owners,
      this.area(),
    );
  });

  private readonly container = viewChild.required<ElementRef<HTMLElement>>('map');
  private map?: L.Map;
  private readonly mapArt = inject(MapArt).art;
  private readonly artLayer = L.layerGroup();
  private readonly worldLayer = L.layerGroup();
  private readonly runLayer = L.layerGroup();
  private readonly beltLayer = L.layerGroup();
  private readonly areaLayer = L.layerGroup();
  private readonly nameLayer = L.layerGroup();
  private nameLabels: L.Tooltip[] = [];
  private fitted = false;

  constructor() {
    this.sidebar.closeWhereItCovers();
    afterNextRender(() => {
      this.map = L.map(this.container().nativeElement, {
        crs: L.CRS.Simple,
        preferCanvas: true,
        minZoom: LeastZoomWithoutMapArt,
        boxZoom: false,
        maxZoom: 3,
        zoomSnap: 0.25,
        attributionControl: false,
      });
      for (const layer of [
        this.artLayer,
        this.worldLayer,
        this.runLayer,
        this.beltLayer,
        this.areaLayer,
        this.nameLayer,
      ])
        layer.addTo(this.map);
      this.map.setView([0, 0], -3);
      this.areaDrag.attach(this.map);
      this.selection.attach(this.map);
      this.map.on('resize', () => this.holdToMapArt());
      this.map.on('zoomend', () => this.declutterNames());
      this.drawMapArt();
      this.drawWorld();
      this.drawRun();
      this.drawArea();
      this.drawNames();
      this.fitToArea();
    });
    const followsTheMapFramesSize = new ResizeObserver(() => this.map?.invalidateSize());
    afterNextRender(() => followsTheMapFramesSize.observe(this.container().nativeElement));
    inject(DestroyRef).onDestroy(() => {
      followsTheMapFramesSize.disconnect();
      if (this.map) removeMapWorkingAroundLeafletAnimations(this.map);
    });
    effect(() => this.fitToArea());
    effect(() => this.drawMapArt());
    effect(() => this.drawWorld());
    effect(() => this.drawRun());
    effect(() => this.drawArea());
    effect(() => this.drawNames());
    effect(() => {
      const run = this.selectedRun();
      this.focused.set(new Set());
      if (!run) return;
      this.fitted = false;
      this.area.set(run.area ?? null);
      this.exclusions.set([...run.exclusions]);
      this.plotWidth.set(foundations(run.plotWidthMetres));
      this.plotDepth.set(foundations(run.plotDepthMetres));
      this.roadX.set(foundations(run.roadXMetres));
      this.roadY.set(foundations(run.roadYMetres));
      this.ceiling.set(ceilingHeights(run.ceilingMetres));
      this.supplyLines.set(run.supplyLines);
      this.footprints.set(run.footprints);
      this.solverTime.set(solverTimeOf(run.seconds));
    });

    effect(() => {
      if (!this.canSelect() && untracked(() => this.selection.selecting())) this.selection.toggle();
    });
  }

  protected async request(): Promise<void> {
    const area = this.area();
    if (!area) return;
    if (this.selection.selecting()) this.selection.toggle();
    this.requesting.set(true);
    this.requestError.set(null);
    try {
      const run = await this.api.invoke(requestArrangement, {
        id: this.id(),
        body: {
          area,
          exclusions: this.exclusions(),
          plotWidthMetres: metres(this.plotWidth()),
          plotDepthMetres: metres(this.plotDepth()),
          roadXMetres: metres(this.roadX()),
          roadYMetres: metres(this.roadY()),
          ceilingMetres: ceilingMetres(this.ceiling()),
          supplyLines: this.supplyLines(),
          footprints: this.footprints(),
          together: serverDefault,
          spotWeight: serverDefault,
          seconds: solverTime(this.solverTime()),
        },
      });
      this.selected.set(run.id);
      this.runs.reload();
    } catch (error) {
      this.requestError.set(problemMessage(error));
    } finally {
      this.requesting.set(false);
    }
  }

  private drawLineItems(lit: MapConveyor[], picked: ReadonlyMap<string, PickedConnections>): void {
    const handovers = new Map<string, readonly string[]>();
    for (const { handovers: across } of picked.values())
      for (const [id, items] of across) handovers.set(id, items);
    const byId = new Map(lit.map((conveyor) => [conveyor.id, conveyor]));
    const contents = new Map(lit.map((conveyor) => [conveyor.id, conveyor.contents]));
    const pieces = lit.map((conveyor) => ({
      id: conveyor.id,
      from: conveyor.curve[0].location,
      to: conveyor.curve[conveyor.curve.length - 1].location,
    }));
    const lengthsCentimetres = new Map(
      lit.map((conveyor): [string, number] => {
        const points = sampleCurve(conveyor.curve);
        let length = 0;
        for (let i = 1; i < points.length; i++)
          length +=
            Math.hypot(points[i][0] - points[i - 1][0], points[i][1] - points[i - 1][1]) * 100;
        return [conveyor.id, length];
      }),
    );
    for (const line of linesToLabel(lineGroups(pieces), (id) => lengthsCentimetres.get(id) ?? 0)) {
      const items = [...lineItems(line, contents, handovers)];
      if (items.length === 0) continue;
      const middle = sampleCurve(byId.get(line[Math.floor(line.length / 2)])!.curve);
      this.itemPill(items, middle[Math.floor(middle.length / 2)]).addTo(this.worldLayer);
    }
  }

  private itemPill(items: readonly string[], at: L.LatLngExpression): L.Marker {
    const html = items
      .map((item) => {
        const icon = this.names.icon(item);
        return icon
          ? `<img src="${escapeHtml(icon)}" alt="" width="18" height="18">`
          : `<span>${escapeHtml(this.names.item(item))}</span>`;
      })
      .join('');
    return L.marker(at, {
      icon: L.divIcon({
        html: `<div class="line-items">${html}</div>`,
        className: '',
        iconSize: [0, 0],
      }),
    }).bindTooltip(items.map((item) => this.names.item(item)).join(', '));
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
    holdToExtent(this.map, extent, LeastZoomWithoutMapArt);
  }

  private drawWorld(): void {
    const world = loaded(this.world);
    const traces = loaded(this.factories) ?? [];
    const running = (this.arrangement.latest()?.factories.length ?? 0) > 0;
    if (!this.map || !world) return;
    this.worldLayer.clearLayers();
    if (running) return;
    const owners = machineOwners(traces);
    const picking = this.focused().size > 0;
    const picked = loaded(this.connectedParts) ?? new Map<string, PickedConnections>();
    const { factories, parts } = relationsOf(picked, (id) => owners.get(id)?.owner?.factoryId);
    const colourOf = (factoryId: string) => factoryColour(traces, factoryId) ?? '#90a4ae';
    const footprints = new Map(world.footprints.map((footprint) => [footprint.id, footprint]));
    const named = (className: string) => this.names.building(className);

    const lit = world.conveyors.filter(
      (conveyor) => parts.has(conveyor.id) && conveyor.curve.length >= 2,
    );
    for (const conveyor of lit) {
      L.polyline(sampleCurve(conveyor.curve), {
        color: colourOf(parts.get(conveyor.id)!),
        weight: 3,
        opacity: 0.9,
      })
        .bindTooltip(named(conveyor.className))
        .addTo(this.worldLayer);
    }
    this.drawLineItems(lit, picked);

    const others = [
      ...world.providers.map((building) => ({ building, colour: '#42a5f5' })),
      ...world.logistics
        .filter((building) => parts.has(building.id))
        .map((building) => ({ building, colour: '#546e7a' })),
      ...world.consumers
        .filter((consumer) => !owners.has(consumer.id))
        .map((building) => ({ building, colour: '#ab47bc' })),
    ];
    for (const { building, colour: own } of others) {
      const station = stationClasses.has(building.className);
      const between = parts.get(building.id);
      const fades = picking && !between;
      const colour = between ? colourOf(between) : station ? '#455a64' : own;
      buildingShape(
        building,
        footprints,
        {
          weight: between ? 2 : 1,
          color: between ? colour : station ? '#263238' : own,
          opacity: fades ? 0.2 : 1,
          fillColor: colour,
          fillOpacity: fades ? 0.1 : station ? 0.9 : 0.6,
        },
        station ? 3 : 2,
      )
        .bindTooltip(station ? `Station · ${named(building.className)}` : named(building.className))
        .addTo(this.worldLayer);
    }

    const points: L.LatLngExpression[] = [];
    for (const machine of [
      ...world.machines,
      ...world.consumers.filter((consumer) => owners.has(consumer.id)),
    ]) {
      const owner = owners.get(machine.id)?.owner;
      points.push(toMapPoint(machine.position));
      const supplied = owner ? factories.get(owner.factoryId) : undefined;
      const fades = picking && !supplied;
      const colour = supplied
        ? colourOf(supplied)
        : fades
          ? '#90a4ae'
          : (owner?.colour ?? '#78909c');
      buildingShape(
        machine,
        footprints,
        {
          color: colour,
          weight: 1,
          opacity: fades ? 0.15 : 0.9,
          fillColor: colour,
          fillOpacity: fades ? 0.1 : owner ? 0.75 : 0.4,
        },
        2,
      )
        .bindTooltip(owner?.name ?? 'No factory')
        .on('click', (event: L.LeafletMouseEvent) => {
          if (!owner || this.drawing() || this.selection.selecting()) return;
          L.DomEvent.stopPropagation(event);
          this.toggleFocus(owner.factoryId);
        })
        .addTo(this.worldLayer);
    }
    if (!this.fitted && !untracked(() => this.area()) && points.length > 0) {
      this.map.fitBounds(L.latLngBounds(points), { padding: [24, 24] });
      this.fitted = true;
    }
  }

  private fitToArea(): void {
    const area = this.area();
    if (!this.map || !area || this.fitted) return;
    this.map.fitBounds(L.latLngBounds(mapBounds(area)), { padding: [24, 24] });
    this.fitted = true;
  }

  private readonly highlighted = computed<ReadonlySet<string>>(() => {
    const focused = this.focused();
    if (focused.size === 0) return focused;
    const arrangement = this.arrangement.latest();
    if (arrangement && this.selected())
      return relatedFactories(focused, arrangement.links) ?? focused;
    const owners = machineOwners(loaded(this.factories) ?? []);
    const picked = loaded(this.connectedParts) ?? new Map<string, PickedConnections>();
    const { factories } = relationsOf(picked, (id) => owners.get(id)?.owner?.factoryId);
    return new Set([...focused, ...factories.keys()]);
  });

  private drawNames(): void {
    const highlighted = this.highlighted();
    const factories = this.areaFactories().filter((factory) => highlighted.has(factory.factoryId));
    const focused = this.focused();
    if (!this.map) return;
    this.nameLayer.clearLayers();
    this.nameLabels = [];
    const ordered = [
      ...factories.filter((factory) => focused.has(factory.factoryId)),
      ...factories.filter((factory) => !focused.has(factory.factoryId)),
    ];
    for (const factory of ordered) {
      const name = L.tooltip({
        permanent: true,
        direction: 'center',
        interactive: true,
        className: focused.has(factory.factoryId) ? 'factory-label picked' : 'factory-label',
      })
        .setLatLng(toMapPoint({ ...factory.middle, z: 0 }))
        .setContent(escapeHtml(factory.name));
      name.on('click', () => this.toggleFocus(factory.factoryId));
      name.addTo(this.nameLayer);
      this.nameLabels.push(name);
    }
    this.declutterNames();
  }

  private declutterNames(): void {
    const shown: DOMRect[] = [];
    for (const name of this.nameLabels) {
      const element = name.getElement();
      if (!element) continue;
      element.style.visibility = '';
      const box = element.getBoundingClientRect();
      const overlaps = shown.some(
        (other) =>
          box.left < other.right &&
          other.left < box.right &&
          box.top < other.bottom &&
          other.top < box.bottom,
      );
      if (overlaps) element.style.visibility = 'hidden';
      else shown.push(box);
    }
  }

  private drawArea(): void {
    const area = this.area();
    const exclusions = this.exclusions();
    if (!this.map) return;
    this.areaLayer.clearLayers();
    if (area)
      L.rectangle(L.latLngBounds(mapBounds(area)), { ...areaStyle, interactive: false }).addTo(
        this.areaLayer,
      );
    exclusions.forEach((exclusion, index) =>
      L.rectangle(L.latLngBounds(mapBounds(exclusion)), exclusionStyle)
        .bindTooltip('No factories here · click to remove')
        .on('click', () =>
          this.exclusions.update((all) => all.filter((_, other) => other !== index)),
        )
        .addTo(this.areaLayer),
    );
  }

  private drawRun(): void {
    const arrangement = this.arrangement.latest();
    const focused = this.focused();
    const colourOf = this.colourOf();
    const ownerOf = this.ownerOf();
    const machines = loaded(this.machines);
    const footprints = new Map(
      (machines?.footprints ?? []).map((footprint) => [footprint.id, footprint]),
    );
    const owned = new Map<string, ArrangedMachineResponse[]>();
    for (const machine of machines?.machines ?? [])
      owned.set(machine.factoryId, [...(owned.get(machine.factoryId) ?? []), machine]);
    if (!this.map) return;
    this.runLayer.clearLayers();
    this.beltLayer.clearLayers();
    if (!arrangement || arrangement.factories.length === 0) return;
    const floor = beltFloor({
      arrangement,
      colourOf,
      names: spotNames(this.names, ownerOf),
      focused,
      levels: null,
    });

    if (arrangement.summary.area) {
      L.rectangle(L.latLngBounds(mapBounds(arrangement.summary.area)), {
        color: dragColours.arrangement,
        weight: 1,
        dashArray: '6 6',
        fill: false,
        interactive: false,
      }).addTo(this.runLayer);
    }

    this.drawBelts(floor);
    for (const { label } of floor.belts)
      if (label)
        this.itemPill([label.item], toMapPoint({ ...label.at, z: 0 })).addTo(this.beltLayer);

    for (const factory of floor.factories) {
      const standing = owned.get(factory.factoryId) ?? [];
      const fade = factory.faded ? 0.25 : 1;
      L.rectangle(L.latLngBounds(mapBounds(factory.plot)), {
        color: factory.colour,
        weight: factory.standsOut ? 4 : 2,
        opacity: fade,
        fillColor: factory.colour,
        fillOpacity: (standing.length > 0 ? 0.15 : 0.45) * fade,
      })
        .bindTooltip(factory.tooltip)
        .on('click', () => this.toggleFocus(factory.factoryId))
        .addTo(this.runLayer);

      for (const moved of placedMachines(standing, footprints, factory.plot)) {
        if (!footprints.has(moved.className)) continue;
        L.polygon(
          footprintShapes(moved, footprints).map((ring) => [ring]),
          {
            fillRule: 'nonzero',
            color: factory.colour,
            weight: 1,
            opacity: fade,
            fillColor: factory.colour,
            fillOpacity: 0.85 * fade,
            interactive: false,
          },
        ).addTo(this.runLayer);
      }
    }
  }

  private drawBelts(floor: BeltFloor): void {
    const at = (point: WorldPoint) => toMapPoint({ ...point, z: 0 });
    for (const mark of floor.belts) {
      const opacity = (full: number) => (mark.faded ? 0.25 : full);
      const line = beltLine(mark.belt.corners);
      L.polyline(line, {
        color: mark.colour,
        weight: mark.standsOut ? 3 : 1.5,
        opacity: opacity(0.9),
        dashArray: mark.belt.pipe ? '6 4' : undefined,
        interactive: false,
      }).addTo(this.beltLayer);
      L.polyline(line, invisibleWidePointingTarget)
        .bindTooltip(() => mark.tooltip, { sticky: true })
        .addTo(this.beltLayer);
      for (const lift of mark.lifts) {
        const where = at(lift.at);
        if (lift.spot?.kind === 'station')
          L.circleMarker(where, {
            radius: mark.standsOut ? 3 : 2,
            weight: 1,
            color: '#212121',
            fillColor: lift.spot.colour,
            fillOpacity: opacity(1),
          })
            .bindTooltip(lift.spot.tooltip)
            .addTo(this.beltLayer);
        else if (lift.spot)
          L.circleMarker(where, {
            radius: mark.standsOut ? 6 : 5,
            weight: 1.5,
            color: '#fafafa',
            opacity: opacity(1),
            fillColor: lift.spot.colour,
            fillOpacity: opacity(1),
          })
            .bindTooltip(lift.spot.tooltip)
            .addTo(this.beltLayer);
        else
          L.circleMarker(where, {
            radius: mark.standsOut ? 3 : 2,
            weight: 1,
            color: '#212121',
            fillColor: lift.colour,
            fillOpacity: opacity(1),
            interactive: false,
          }).addTo(this.beltLayer);
        if (lift.ring)
          L.circleMarker(where, {
            radius: 6,
            weight: 2,
            color: '#ffb300',
            fill: false,
            opacity: opacity(1),
            interactive: false,
          }).addTo(this.beltLayer);
      }
    }

    for (const way of floor.ways) {
      const opacity = (full: number) => (way.faded ? 0.25 : full);
      const weight = way.standsOut ? 3 : 1.5;
      const line = way.points.map(at);
      L.polyline(line, {
        color: way.colour,
        weight,
        opacity: opacity(0.8),
        dashArray: '2 4',
        interactive: false,
      }).addTo(this.beltLayer);
      L.polyline(line, invisibleWidePointingTarget)
        .bindTooltip(way.tooltip, { sticky: true })
        .addTo(this.beltLayer);
      for (const link of way.links)
        L.polyline(link.map(at), {
          color: way.colour,
          weight,
          opacity: opacity(0.9),
          interactive: false,
        }).addTo(this.beltLayer);
      L.circleMarker(at(way.entry), {
        radius: 6,
        weight: 2,
        color: '#ffb300',
        fill: false,
        opacity: opacity(1),
        interactive: false,
      }).addTo(this.beltLayer);
      if (way.spot)
        L.circleMarker(at(way.spot.at), {
          radius: 5,
          weight: 1.5,
          color: '#fafafa',
          opacity: opacity(1),
          fillColor: way.spot.colour,
          fillOpacity: opacity(1),
        })
          .bindTooltip(way.spot.tooltip)
          .addTo(this.beltLayer);
    }

    for (const crossing of floor.crossings)
      L.marker(at(crossing.at), {
        icon: L.divIcon({ html: '×', className: 'crossing-mark', iconSize: [16, 16] }),
        opacity: crossing.faded ? 0.25 : 1,
      })
        .bindTooltip(crossing.tooltip)
        .addTo(this.beltLayer);

    for (const joint of floor.joints) {
      const [lat, lng] = at(joint.at);
      const [mergerHalfSide, splitterHalfDiagonal] = [2.5, 3.5];
      const shape: [number, number][] =
        joint.kind === 'merger'
          ? [
              [lat - mergerHalfSide, lng - mergerHalfSide],
              [lat - mergerHalfSide, lng + mergerHalfSide],
              [lat + mergerHalfSide, lng + mergerHalfSide],
              [lat + mergerHalfSide, lng - mergerHalfSide],
            ]
          : [
              [lat - splitterHalfDiagonal, lng],
              [lat, lng + splitterHalfDiagonal],
              [lat + splitterHalfDiagonal, lng],
              [lat, lng - splitterHalfDiagonal],
            ];
      L.polygon(shape, {
        color: '#111111',
        weight: 1,
        opacity: joint.faded ? 0.25 : 1,
        fillColor: joint.colour,
        fillOpacity: joint.faded ? 0.25 : 1,
      })
        .bindTooltip(joint.tooltip)
        .addTo(this.beltLayer);
    }
  }
}
