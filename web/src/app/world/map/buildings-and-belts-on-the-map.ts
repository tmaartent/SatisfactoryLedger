import { computed, inject, Signal, signal, untracked } from '@angular/core';
import { Router } from '@angular/router';
import * as L from 'leaflet';

import { FootprintDocument } from '../../api/models/footprint-document';
import { MapBuilding } from '../../api/models/map-building';
import { MapConveyor } from '../../api/models/map-conveyor';
import { MapMachine } from '../../api/models/map-machine';
import { MapProvider } from '../../api/models/map-provider';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { CatalogNames } from '../../shared/catalog-names';
import { positionInMetres } from '../../shared/display';
import { touchScreen } from '../../shared/touch-screen';
import { OutlinedFactory } from '../area/factory-outlines';
import { linkTo } from '../area/see-in-3d';
import { BuildableText, BuildingText, ConveyorText } from '../buildable-text';
import { HeldBackMachine } from '../explain/explainer';
import { LimitFacts, limitText } from '../limit-text';
import {
  ConveyorLook,
  LogisticsFillOnTheMap,
  buildingColour,
  conveyorColours,
  conveyorLook,
  providerEdgeOnTheMap,
} from '../piece-colour';
import { buildingShape } from './building-shape';
import { FadedOpacity } from './fading';
import { layerOnTheMap } from './layer-on-the-map';
import { Strength } from './layers-by-tab';
import {
  buildingStyle,
  Contents,
  describeContents,
  escapeHtml,
  iconTag,
  locate,
  sampleCurve,
  toMapPoint,
} from './map-model';
import { ShownFromAbove } from '../shown/what-is-shown';
import { sampleCurve3d } from '../area/area-model';
import { ViewAsked } from './map-view';

const ConveyorLines: Record<ConveyorLook, { weight: number; opacity: number }> = {
  trouble: { weight: 4, opacity: 1 },
  shortOfHeadLift: { weight: 3.5, opacity: 1 },
  belt: { weight: 1.5, opacity: 0.6 },
  pipe: { weight: 2.5, opacity: 0.6 },
};
const Ring = { radius: 12, color: '#ffeb3b', weight: 2, fill: false, interactive: false };
const Dots = { provider: 5, logisticsOrConsumer: 2 };
const TrainPlatforms = new Set([
  'Build_TrainDockingStation_C',
  'Build_TrainDockingStationLiquid_C',
]);

type BuildingsOrLines = 'buildings' | 'belts' | 'pipes';

const eachWithItsOwnStrength: readonly BuildingsOrLines[] = ['belts', 'pipes', 'buildings'];

export type Highlight =
  | {
      readonly of: 'factory';
      readonly factoryId: string;
      readonly pieces: ReadonlySet<string>;
      readonly own: ReadonlySet<string>;
    }
  | { readonly of: 'status'; readonly pieces: ReadonlySet<string> };

export interface BuildingsAndBeltsView {
  readonly snapshot: () => { id: string } | undefined;
  readonly world: () => WorldMapResponse | undefined;
  readonly says: () => BuildableText;
  readonly highlight: () => Highlight | null;
  readonly shown: () => ShownFromAbove;
  readonly strength: (of: BuildingsOrLines) => Strength;
  readonly keepsTheLogisticsOfTheFactory: () => boolean;
  readonly platformsAreOnTheRailLayer: () => boolean;
  readonly explainable: (machine: Pick<HeldBackMachine, 'limit'>) => boolean;
  readonly explain: (machine: HeldBackMachine) => void;
  readonly highlightFactory: (factoryId: string) => void;
  readonly openFactory: (factoryId: string) => void;
}

export interface BuildingsAndBeltsOnTheMap {
  readonly highlighted: Signal<ViewAsked | null>;
  placeOf(piece: string): [number, number] | null;
  openTooltip(piece: string, at: [number, number]): void;
  attach(map: L.Map): void;
}

export function buildingsAndBeltsOnTheMap(view: BuildingsAndBeltsView): BuildingsAndBeltsOnTheMap {
  const names = inject(CatalogNames);
  const router = inject(Router);
  const groups = {
    belts: L.layerGroup(),
    pipes: L.layerGroup(),
    alongBelts: L.layerGroup(),
    alongPipes: L.layerGroup(),
    storageAndConsumers: L.layerGroup(),
    providers: L.layerGroup(),
    machines: L.layerGroup(),
    rings: L.layerGroup(),
  };
  const groupsOf: Record<BuildingsOrLines, readonly L.LayerGroup[]> = {
    belts: [groups.belts, groups.alongBelts],
    pipes: [groups.pipes, groups.alongPipes],
    buildings: [groups.machines, groups.providers, groups.storageAndConsumers, groups.rings],
  };
  const logisticsOfTheFactory = L.layerGroup();
  const shapes = new Map<string, L.Path>();
  const lines = new Map<string, L.Polyline>();
  const tapped = signal<string | null>(null);
  const footprints = computed(
    () =>
      new Map(
        (view.world()?.footprints ?? []).map((footprint): [string, FootprintDocument] => [
          footprint.id,
          footprint,
        ]),
      ),
  );
  const highlightedPlaces = computed(() => {
    const pieces = view.highlight()?.pieces;
    const world = view.world();
    if (!pieces || !world) return [];
    return [
      ...[...world.machines, ...world.consumers]
        .filter((building) => pieces.has(building.id))
        .map((building) => toMapPoint(building.position)),
      ...world.conveyors
        .filter((conveyor) => pieces.has(conveyor.id))
        .map((conveyor) => locate(world, conveyor.id))
        .filter((point) => point !== null),
    ];
  });

  const icon = (className: string | null | undefined) => iconTag(names.icon(className));
  const nameOf = (className: string) => `${icon(className)}<b>${names.building(className)}</b>`;
  const listed = (contents: Contents | null | undefined) =>
    describeContents(contents, (item) => names.item(item));
  const limitLine = (finding: LimitFacts) => {
    const text = limitText(finding, (item) => names.item(item));
    return text ? `${text}<br>` : '';
  };

  const openLabel = (shape: L.Path, owner: OutlinedFactory) => {
    shape.openTooltip();
    const label = shape.getTooltip()?.getElement();
    if (!label) return;
    label.style.pointerEvents = 'auto';
    label.onclick = (event) => {
      event.stopPropagation();
      view.openFactory(owner.factoryId);
    };
  };
  const factoryIsHighlighted = ({ factoryId }: OutlinedFactory) => {
    const highlight = view.highlight();
    return highlight?.of === 'factory' && highlight.factoryId === factoryId;
  };
  const onClick = (shape: L.Path, act: () => void) =>
    shape.on('click', (event: L.LeafletMouseEvent) => {
      L.DomEvent.stopPropagation(event);
      act();
    });
  const opensFactory = (shape: L.Path, id: string, owner: OutlinedFactory) => {
    onClick(shape, () => {
      if (!touchScreen() || (tapped() === id && factoryIsHighlighted(owner))) {
        view.openFactory(owner.factoryId);
        return;
      }
      view.highlightFactory(owner.factoryId);
      tapped.set(id);
      openLabel(shape, owner);
    });
    if (untracked(tapped) === id) openLabel(shape, owner);
  };

  const hidden = new Set<string>();
  const hideOrShow = (building: MapBuilding | MapMachine, shape: L.Path) => {
    const isShown = view.shown().building(building);
    if (isShown !== hidden.has(building.id)) return;
    shape.setStyle({ stroke: isShown, fill: isShown, interactive: isShown });
    if (isShown) {
      hidden.delete(building.id);
      return;
    }
    hidden.add(building.id);
    shape.closeTooltip();
    if (untracked(tapped) === building.id) tapped.set(null);
  };
  const drawnAnew = (building: MapBuilding | MapMachine, shape: L.Path) => {
    shapes.set(building.id, shape);
    hidden.delete(building.id);
    untracked(() => hideOrShow(building, shape));
  };

  const faded = new Set<BuildingsOrLines>();
  const atFullStrength = new WeakMap<L.Path, L.PathOptions>();
  const fadeOrNot = (shape: L.Path, isFaded: boolean) =>
    shape.setStyle(
      isFaded
        ? { opacity: FadedOpacity, fillOpacity: FadedOpacity }
        : (atFullStrength.get(shape) ?? {}),
    );
  const drawnAtItsStrength = (shape: L.Path, of: BuildingsOrLines) => {
    const { opacity, fillOpacity } = shape.options;
    atFullStrength.set(shape, { opacity, fillOpacity });
    if (faded.has(of)) fadeOrNot(shape, true);
  };
  const pathsIn = (group: L.LayerGroup) =>
    group.getLayers().filter((shape) => shape instanceof L.Path);
  const linesUnderTheBuildings = () => {
    for (const group of [groups.pipes, groups.belts])
      for (const line of pathsIn(group).reverse()) line.bringToBack();
    for (const group of [groups.alongBelts, groups.alongPipes, groups.rings])
      for (const shape of pathsIn(group)) shape.bringToFront();
  };
  const showLogisticsOfTheFactory = (map: L.Map) => {
    logisticsOfTheFactory.clearLayers();
    const highlight = view.highlight();
    if (!view.keepsTheLogisticsOfTheFactory() || highlight?.of !== 'factory') return;
    logisticsOfTheFactory.addTo(map);
    for (const piece of highlight.own) {
      const shape = shapes.get(piece);
      const isLogistics =
        shape && [...groupsOf.belts, ...groupsOf.pipes].some((group) => group.hasLayer(shape));
      if (isLogistics) logisticsOfTheFactory.addLayer(shape);
    }
    linesUnderTheBuildings();
  };
  const showAtItsStrength = (map: L.Map, of: BuildingsOrLines, strength: Strength) => {
    if (faded.has(of) !== (strength === 'faded')) {
      if (!faded.delete(of)) faded.add(of);
      for (const shape of groupsOf[of].flatMap(pathsIn)) fadeOrNot(shape, faded.has(of));
    }
    if (strength === 'hidden') {
      for (const group of groupsOf[of]) group.remove();
      if (of === 'buildings') tapped.set(null);
      return;
    }
    for (const group of groupsOf[of]) group.addTo(map);
  };
  const showAllAtTheirStrength = (map: L.Map) => {
    const strengths = eachWithItsOwnStrength.map((of) => ({ of, strength: view.strength(of) }));
    const comesBack = strengths.some(
      ({ of, strength }) =>
        strength !== 'hidden' && groupsOf[of].some((group) => !map.hasLayer(group)),
    );
    if (comesBack) logisticsOfTheFactory.clearLayers();
    for (const { of, strength } of strengths) showAtItsStrength(map, of, strength);
    if (comesBack) linesUnderTheBuildings();
  };

  const platformTexts = new Map<string, string>();
  const tellOfPlatforms = () => {
    const isSaidByTheRailLayer = view.platformsAreOnTheRailLayer();
    for (const [platform, text] of platformTexts) {
      const shape = shapes.get(platform);
      if (isSaidByTheRailLayer) shape?.unbindTooltip();
      else if (shape?.getTooltip()?.getContent() !== text) shape?.bindTooltip(text);
    }
  };
  const tellOf = ({ id, className }: MapBuilding | MapProvider, shape: L.Path, text: string) => {
    if (TrainPlatforms.has(className)) platformTexts.set(id, text);
    else shape.bindTooltip(text);
  };

  const drawMachine = (machine: MapMachine) => {
    const it = view.says().building({ id: machine.id, kind: 'machine' });
    const { finding } = it;
    const owner = it.owner?.owner;
    const heldBack = !owner && finding && view.explainable(finding) ? finding : null;
    const shape = buildingShape(
      machine,
      footprints(),
      buildingStyle(
        buildingColour('machine', finding?.limit, 'map'),
        owner?.colour,
        litIn(view.highlight(), machine.id),
      ),
    )
      .bindTooltip(
        `${nameOf(machine.className)} · ${names.recipe(machine.recipe)}<br>` +
          `${it.status}<br>` +
          (finding ? limitLine(finding) : '') +
          (machine.inputContents ? `In: ${listed(machine.inputContents)}<br>` : '') +
          (machine.outputContents ? `Out: ${listed(machine.outputContents)}<br>` : '') +
          factoryLine(owner) +
          (heldBack ? 'Click to explain why<br>' : '') +
          positionInMetres(machine.position),
      )
      .addTo(groups.machines);
    if (owner) opensFactory(shape, machine.id, owner);
    if (heldBack)
      onClick(shape, () =>
        view.explain({
          className: machine.className,
          recipe: machine.recipe,
          limit: heldBack.limit,
        }),
      );
    drawnAnew(machine, shape);
  };

  const cutLines = new Set<string>();
  const cutToWhatIsShown = (conveyor: MapConveyor, line: L.Polyline) => {
    const parts = view.shown().partsOf(conveyor.id, () => sampleCurve3d(conveyor.curve));
    if (parts === 'whole') {
      if (cutLines.delete(conveyor.id)) line.setLatLngs(sampleCurve(conveyor.curve));
      return;
    }
    cutLines.add(conveyor.id);
    line.closeTooltip();
    line.closePopup();
    line.setLatLngs(parts.map((part) => part.map(toMapPoint)));
  };

  const drawConveyor = (conveyor: MapConveyor) => {
    const it = view.says().conveyor(conveyor);
    const { bottleneck } = it;
    const look = conveyorLook(conveyor, bottleneck !== null);
    const line = L.polyline(sampleCurve(conveyor.curve), {
      color: conveyorColours[look],
      ...ConveyorLines[look],
    });
    line.bindTooltip(
      (bottleneck
        ? `<b>${bottleneck.title}</b> · ${icon(conveyor.className)}${names.building(conveyor.className)}<br>` +
          bottleneck.carries
        : nameOf(conveyor.className)) +
        (it.contents ? `<br>${it.contents.label}: ${listed(it.contents.contents)}` : '') +
        (it.inTheModel ? `<br>${it.inTheModel.label}: ${it.inTheModel.text}` : '') +
        (it.headLift ? `<br>${it.headLift}` : ''),
    );
    const trouble = troublePopup(conveyor, it);
    if (trouble) line.bindPopup(trouble).on('popupopen', () => line.closeTooltip());
    const of = conveyor.kind === 'pipe' ? 'pipes' : 'belts';
    line.addTo(groups[of]);
    drawnAtItsStrength(line, of);
    shapes.set(conveyor.id, line);
    lines.set(conveyor.id, line);
    cutLines.delete(conveyor.id);
    untracked(() => cutToWhatIsShown(conveyor, line));
  };

  const troublePopup = (conveyor: MapConveyor, says: ConveyorText): HTMLElement | null => {
    if (!says.bottleneck && !says.looseEnds) return null;
    const popup = document.createElement('div');
    popup.innerHTML = [
      nameOf(conveyor.className),
      ...(says.bottleneck ? [`<b>${says.bottleneck.title}</b>: ${says.bottleneck.carries}`] : []),
      ...(says.looseEnds ? [`<b>${says.looseEnds}</b>`] : []),
    ].join('<br>');
    const snapshot = view.snapshot()?.id;
    const link = snapshot && linkTo({ snapshot, conveyor });
    if (link) popup.append(seeIn3d(router, link));
    return popup;
  };

  const drawProvider = (provider: MapProvider) => {
    const shape = buildingShape(
      provider,
      footprints(),
      {
        color: providerEdgeOnTheMap(provider.purity),
        weight: 2,
        fillColor: buildingColour('provider', undefined, 'map'),
        fillOpacity: 0.6,
      },
      Dots.provider,
    ).addTo(groups.providers);
    tellOf(
      provider,
      shape,
      nameOf(provider.className) +
        (provider.resource ? ` · ${icon(provider.resource)}${names.item(provider.resource)}` : '') +
        (provider.purity ? ` · ${provider.purity}` : '') +
        '<br>' +
        stationLines(view.says().building({ id: provider.id, kind: 'provider' })) +
        positionInMetres(provider.position),
    );
    shapes.set(provider.id, shape);
  };

  const drawLogisticsOrConsumer = (building: MapBuilding, kind: 'logistics' | 'consumer') => {
    const it = view.says().building({ id: building.id, kind });
    const generator = kind === 'consumer' && it.burns !== null ? it.finding : undefined;
    const colour = buildingColour(kind, generator?.limit, 'map');
    const owner = it.owner?.owner;
    const lit = litIn(view.highlight(), building.id);
    const along = kind === 'logistics' ? logisticsAlong(building.className) : null;
    const shape = buildingShape(
      building,
      footprints(),
      generator || owner || lit !== null
        ? buildingStyle(colour, owner?.colour, lit)
        : {
            color: colour,
            weight: 1,
            fillColor: kind === 'consumer' ? colour : LogisticsFillOnTheMap,
            fillOpacity: 0.5,
          },
      Dots.logisticsOrConsumer,
    ).addTo(
      along ? groups[along === 'belts' ? 'alongBelts' : 'alongPipes'] : groups.storageAndConsumers,
    );
    drawnAtItsStrength(shape, along ?? 'buildings');
    tellOf(
      building,
      shape,
      `${nameOf(building.className)}<br>` +
        (generator && it.burns
          ? `Burns ${icon(it.burns)}${names.item(it.burns)} · ${it.status}<br>` +
            limitLine(generator)
          : '') +
        stationLines(it) +
        (building.contents ? `Holds: ${listed(building.contents)}<br>` : '') +
        factoryLine(owner) +
        positionInMetres(building.position),
    );
    if (owner) opensFactory(shape, building.id, owner);
    drawnAnew(building, shape);
  };

  const redrawing =
    (
      emptied: readonly L.LayerGroup[],
      draw: (world: WorldMapResponse) => void,
      onceDrawn: (map: L.Map) => void = () => undefined,
    ) =>
    (map: L.Map) => {
      const open = [...shapes].find(([, shape]) => shape.getTooltip()?.isOpen());
      const at = open?.[1].getTooltip()?.getLatLng();
      const world = view.world();
      for (const group of emptied) group.clearLayers();
      if (world) draw(world);
      untracked(() => onceDrawn(map));
      const redrawn = open && shapes.get(open[0]);
      if (at && redrawn && redrawn !== open[1] && !redrawn.getTooltip()?.isOpen())
        redrawn.openTooltip(at);
    };

  const layer = layerOnTheMap({
    add: (map) => {
      map.on('click', () => tapped.set(null));
    },
    draws: [
      showAllAtTheirStrength,
      redrawing(
        [groups.belts, groups.pipes],
        ({ conveyors }) => conveyors.forEach(drawConveyor),
        showLogisticsOfTheFactory,
      ),
      () => {
        view.shown();
        for (const conveyor of untracked(view.world)?.conveyors ?? []) {
          const line = lines.get(conveyor.id);
          if (line) cutToWhatIsShown(conveyor, line);
        }
      },
      redrawing([groups.machines], ({ machines }) => machines.forEach(drawMachine)),
      redrawing(
        [groups.providers],
        ({ providers }) => providers.forEach(drawProvider),
        tellOfPlatforms,
      ),
      redrawing(
        [groups.alongBelts, groups.alongPipes, groups.storageAndConsumers],
        ({ logistics, consumers }) => {
          for (const building of logistics) drawLogisticsOrConsumer(building, 'logistics');
          for (const building of consumers) drawLogisticsOrConsumer(building, 'consumer');
        },
        (map) => {
          tellOfPlatforms();
          showLogisticsOfTheFactory(map);
        },
      ),
      tellOfPlatforms,
      showLogisticsOfTheFactory,
      () => {
        view.shown();
        const world = untracked(view.world);
        if (!world) return;
        for (const building of [...world.machines, ...world.logistics, ...world.consumers]) {
          const shape = shapes.get(building.id);
          if (shape) hideOrShow(building, shape);
        }
      },
      () => {
        groups.rings.clearLayers();
        if (view.highlight()?.of !== 'status') return;
        for (const place of highlightedPlaces()) L.circleMarker(place, Ring).addTo(groups.rings);
      },
    ],
  });

  return {
    highlighted: computed(() => {
      const places = highlightedPlaces();
      return places.length > 0 ? { bounds: L.latLngBounds(places), margin: 48, maxZoom: 1 } : null;
    }),
    placeOf: (piece) => {
      const world = view.world();
      return world ? locate(world, piece) : null;
    },
    openTooltip: (piece, at) => {
      if (!hidden.has(piece)) shapes.get(piece)?.openTooltip(at);
    },
    attach: layer.attach,
  };
}

function logisticsAlong(className: string): 'belts' | 'pipes' | null {
  if (className.startsWith('Build_ConveyorAttachment')) return 'belts';
  return /^Build_(Pipeline|Valve)/.test(className) ? 'pipes' : null;
}

function litIn(highlight: Highlight | null, id: string): boolean | null {
  if (!highlight) return null;
  return (highlight.of === 'factory' ? highlight.own : highlight.pieces).has(id);
}

function seeIn3d(router: Router, link: NonNullable<ReturnType<typeof linkTo>>): HTMLAnchorElement {
  const target = router.createUrlTree(link.route, { queryParams: link.query });
  const anchor = document.createElement('a');
  anchor.className = 'see-in-3d';
  anchor.textContent = 'See in 3D';
  anchor.href = router.serializeUrl(target);
  anchor.addEventListener('click', (event) => {
    if (event.button !== 0 || event.ctrlKey || event.metaKey || event.shiftKey) return;
    event.preventDefault();
    void router.navigateByUrl(target);
  });
  return anchor;
}

function stationLines({ station, inTheModel }: BuildingText): string {
  return [...station, ...(inTheModel ? [inTheModel.text] : [])]
    .map((line) => `${escapeHtml(line)}<br>`)
    .join('');
}

function factoryLine(owner: OutlinedFactory | undefined): string {
  const open = touchScreen() ? 'tap again to open' : 'click to open';
  return owner ? `Factory <b>${escapeHtml(owner.name)}</b> · ${open}<br>` : '';
}
