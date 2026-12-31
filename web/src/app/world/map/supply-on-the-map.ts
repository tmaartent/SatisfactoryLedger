import { computed, Signal, signal } from '@angular/core';
import * as L from 'leaflet';

import { AnalysisResponse } from '../../api/models/analysis-response';
import { UnknownSupplyFinding } from '../../api/models/unknown-supply-finding';
import { UnusedSupplyFinding } from '../../api/models/unused-supply-finding';
import { CatalogNames } from '../../shared/catalog-names';
import { perMinute, Position } from '../../shared/display';
import { touchScreen } from '../../shared/touch-screen';
import { layerOnTheMap } from './layer-on-the-map';
import { escapeHtml, iconTag, toMapPoint } from './map-model';
import { MapView } from './map-view';

export type SupplyKind = 'unused' | 'unknown';

export interface Delivery {
  readonly item: string;
  readonly rate: number;
}

export type UnknownSupplyListed = UnknownSupplyFinding & { readonly deliveries: Delivery[] };

export interface SupplyOnTheMap {
  readonly unused: Signal<UnusedSupplyFinding[]>;
  readonly unknown: Signal<UnknownSupplyListed[]>;
  readonly legend: Signal<readonly RingPart[]>;
  attach(map: L.Map): void;
}

export interface SupplyOnTheMapView {
  readonly analysis: () => Pick<AnalysisResponse, 'unusedSupply' | 'unknownSupply'> | undefined;
  readonly listed: () => SupplyKind | null;
  readonly chosen: () => string | undefined;
  readonly choose: (id: string) => void;
  readonly names: Pick<CatalogNames, 'item' | 'building' | 'icon'>;
  readonly mapView: Pick<MapView, 'highlight'>;
}

interface RingPart {
  readonly label: string;
  readonly colour: string;
}

interface Source {
  readonly id: string;
  readonly className: string;
  readonly item: string;
  readonly rate: number;
  readonly ring: ReadonlyMap<RingPart, number>;
  readonly position: Position;
  readonly says: string;
}

const SupplyPane = 'supply';
const AboveTheMarkers = '610';
const LeastPartLeft = 0.001;
const AmountsFromZoom = -1;
const SmallestIcon = 24;
const LargestIcon = 38;
const IconWithItsAmount = LargestIcon + 18;

const leftOver: RingPart = { label: 'Left over', colour: '#ffca28' };
const taken: RingPart = { label: 'Taken', colour: '#546e7a' };
const longStock: RingPart = { label: 'Stock for 30 minutes or more', colour: '#66bb6a' };
const shortStock: RingPart = { label: 'Stock for less than 30 minutes', colour: '#ffa726' };
const noKnownStock: RingPart = { label: 'Stock not known', colour: '#ef5350' };

const ringParts: Record<SupplyKind, readonly RingPart[]> = {
  unused: [leftOver, taken],
  unknown: [longStock, shortStock, noKnownStock],
};

const leftOf = ({ offered, delivered }: UnusedSupplyFinding) => offered - delivered;

const stockOf = ({ confirmed, stockMinutes }: UnknownSupplyFinding) => {
  if (confirmed) return longStock;
  return stockMinutes === null ? noKnownStock : shortStock;
};

const total = (sources: readonly Source[]) => sources.reduce((sum, { rate }) => sum + rate, 0);

export function supplyOnTheMap(view: SupplyOnTheMapView): SupplyOnTheMap {
  const { names } = view;
  const zoom = signal(0);
  const icons = L.layerGroup();

  const unused = computed(() =>
    [...(view.analysis()?.unusedSupply ?? [])].sort((a, b) => leftOf(b) - leftOf(a)),
  );
  const unknown = computed(() =>
    (view.analysis()?.unknownSupply ?? []).map((supply) => ({
      ...supply,
      deliveries: Object.entries(supply.delivered)
        .map(([item, rate]) => ({ item, rate }))
        .sort((a, b) => b.rate - a.rate),
    })),
  );

  const named = (id: string, name: string) => `${iconTag(names.icon(id))}${escapeHtml(name)}`;
  const itemNamed = (item: string) => named(item, names.item(item));
  const sourceNamed = (className: string) =>
    `<b>${named(className, names.building(className))}</b>`;

  const unusedSource = (supply: UnusedSupplyFinding): Source[] => {
    const { id, className, item, offered, delivered, position } = supply;
    const rate = leftOf(supply);
    if (!position || rate < offered * LeastPartLeft) return [];
    const says = [
      sourceNamed(className),
      `${itemNamed(item)} · ${perMinute(rate)} left of ${perMinute(offered)}`,
    ].join('<br>');
    const ring = new Map([
      [leftOver, rate],
      [taken, delivered],
    ]);
    return [{ id, className, item, rate, ring, position, says }];
  };

  const unknownSource = (supply: UnknownSupplyListed): Source[] => {
    const { id, className, deliveries, stockMinutes, position } = supply;
    if (!position || deliveries.length === 0) return [];
    const says = [
      sourceNamed(className),
      ...deliveries.map(({ item, rate }) => `${itemNamed(item)} · ${perMinute(rate)}`),
      stockMinutes === null ? noKnownStock.label : `Stock lasts ${Math.round(stockMinutes)} min`,
    ].join('<br>');
    return [
      { id, className, ...deliveries[0], ring: new Map([[stockOf(supply), 1]]), position, says },
    ];
  };

  const sources = computed(() => {
    const listed = view.listed();
    if (!listed) return [];
    const drawn =
      listed === 'unused' ? unused().flatMap(unusedSource) : unknown().flatMap(unknownSource);
    return drawn.sort((a, b) => b.rate - a.rate);
  });

  const merged = (map: L.Map): Source[][] => {
    const groups: Source[][] = [];
    for (const source of sources()) {
      const group = groups.find(
        ([first]) => first.item === source.item && wouldOverlap(map, first, source, zoom()),
      );
      if (group) group.push(source);
      else groups.push([source]);
    }
    return groups;
  };

  const click = (map: L.Map, group: readonly Source[]) => {
    const [first] = group;
    const comeApart = group.some((source) => !wouldOverlap(map, first, source, map.getMaxZoom()));
    if (comeApart) {
      const bounds = L.latLngBounds(group.map(({ position }) => toMapPoint(position)));
      view.mapView.highlight({ bounds, margin: LargestIcon });
      return;
    }
    const at = group.findIndex(({ id }) => id === view.chosen());
    view.choose(group[(at + 1) % group.length].id);
  };

  const draw = (map: L.Map) => {
    icons.clearLayers();
    const groups = merged(map);
    const most = Math.max(...groups.map(total));
    const wouldNeverComeApart = (one: Source, other: Source) =>
      wouldOverlap(map, one, other, map.getMaxZoom());
    for (const [at, group] of groups.entries()) {
      const [first] = group;
      const otherItemsInItsPlace = groups
        .slice(0, at)
        .filter(([other]) => wouldNeverComeApart(first, other)).length;
      const down = otherItemsInItsPlace * IconWithItsAmount;
      const rate = total(group);
      const size = Math.round(
        SmallestIcon + (LargestIcon - SmallestIcon) * Math.sqrt(rate / most || 0),
      );
      const isMerged = group.length > 1;
      const amount = isMerged || zoom() >= AmountsFromZoom ? perMinute(rate) : '';
      const name = isMerged
        ? `${group.length} sources of ${names.item(first.item)}`
        : names.building(first.className);
      const place = toMapPoint(first.position);
      const marker = L.marker(place, {
        pane: SupplyPane,
        zIndexOffset: soItsAmountLiesOverTheIconsBelowIt(map, place),
        keyboard: false,
        icon: L.divIcon({
          className: '',
          iconSize: [0, 0],
          iconAnchor: [0, -down],
          html: iconHtml({
            name,
            size,
            ring: ringOf(group),
            picture: names.icon(first.item),
            initials: initialsOf(names.item(first.item)),
            text: isMerged ? `${group.length} × · ${amount}` : amount,
          }),
        }),
      });
      marker
        .bindTooltip(isMerged ? `<b>${escapeHtml(name)}</b><br>${amount} together` : first.says, {
          direction: 'top',
          offset: [0, down - size / 2],
        })
        .on('click', () => {
          if (touchScreen()) marker.closeTooltip();
          click(map, group);
        })
        .addTo(icons);
    }
  };

  return {
    unused,
    unknown,
    legend: computed(() => {
      const listed = view.listed();
      return listed ? ringParts[listed] : [];
    }),
    attach: layerOnTheMap({
      add: (map) => {
        map.createPane(SupplyPane).style.zIndex = AboveTheMarkers;
        zoom.set(map.getZoom());
        map.on('zoomend', () => zoom.set(map.getZoom()));
        icons.addTo(map);
      },
      draws: [draw],
    }).attach,
  };
}

function wouldOverlap(map: L.Map, one: Source, other: Source, zoom: number): boolean {
  const [a, b] = [one, other].map(({ position }) => map.project(toMapPoint(position), zoom));
  return a.distanceTo(b) < LargestIcon;
}

function soItsAmountLiesOverTheIconsBelowIt(map: L.Map, place: [number, number]): number {
  const zIndexLeafletGives = map.latLngToLayerPoint(place).y;
  return -2 * zIndexLeafletGives;
}

const initialsOf = (name: string) =>
  name
    .split(' ')
    .map((word) => word.charAt(0).toUpperCase())
    .slice(0, 2)
    .join('');

function ringOf(group: readonly Source[]): string {
  const parts = new Map<RingPart, number>();
  for (const { ring } of group)
    for (const [part, amount] of ring) parts.set(part, (parts.get(part) ?? 0) + amount);
  const whole = [...parts.values()].reduce((sum, amount) => sum + amount, 0);
  let from = 0;
  const arcs = Object.values(ringParts)
    .flat()
    .flatMap((part) => {
      const amount = parts.get(part);
      if (!amount) return [];
      const to = from + (100 * amount) / whole;
      const arc = `${part.colour} ${from}% ${to}%`;
      from = to;
      return [arc];
    });
  return `conic-gradient(${arcs.join(', ')})`;
}

function iconHtml(icon: {
  readonly name: string;
  readonly size: number;
  readonly ring: string;
  readonly picture: string | null;
  readonly initials: string;
  readonly text: string;
}): string {
  const picture = icon.picture
    ? `<img src="${escapeHtml(icon.picture)}" alt="">`
    : escapeHtml(icon.initials);
  const text = icon.text ? `<span class="amount">${icon.text}</span>` : '';
  return (
    `<button type="button" tabindex="-1" class="supply-marker" aria-label="${escapeHtml(icon.name)}" ` +
    `style="--size: ${icon.size}px; --ring: ${icon.ring}"><span class="item">${picture}</span>${text}</button>`
  );
}
