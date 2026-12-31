import { computed, Signal } from '@angular/core';

import { PipeDesignTabKey } from '../design-risks/pipe-risk-choice';
import { DronesTabKey } from '../drones/drones-on-the-map';
import { RailDesignTabKey, TrainsTabKey } from '../rails/rail-risk-choice';
import { PathDesignTabKey } from '../vehicles/path-design-choice';
import { VehiclesTabKey } from '../vehicles/vehicle-choice';
import { SupplyKind } from './supply-on-the-map';

export type SwitchedLayer = 'rails' | 'vehiclePaths' | 'flightLines';

export type Layer = 'buildings' | 'foundations' | 'belts' | 'pipes' | SwitchedLayer;

export type Strength = 'shown' | 'faded' | 'hidden';

interface TabOnTheMap {
  readonly own?: SwitchedLayer;
  readonly fades?: readonly Layer[];
  readonly hides?: readonly Layer[];
  readonly dimsThePicture?: true;
  readonly keepsTheLogisticsOfAFactory?: true;
  readonly listsSupply?: SupplyKind;
}

export interface LayersByTabView {
  readonly openTab: () => string | undefined;
  readonly closed: () => boolean;
  readonly hasSnapshot: () => boolean;
  readonly highlightsAFactory: () => boolean;
  readonly switchedOn: Readonly<Record<SwitchedLayer, () => boolean>>;
}

export interface LayersByTab {
  readonly dimsThePicture: Signal<boolean>;
  readonly showsNodes: Signal<boolean>;
  readonly listsSupply: Signal<SupplyKind | null>;
  readonly keepsTheLogisticsOfTheFactory: Signal<boolean>;
  readonly logisticsInTheLegend: Signal<string | null>;
  strength(layer: Layer): Strength;
  offersSwitch(layer: SwitchedLayer): boolean;
  inTheLegend(layer: Layer): boolean;
}

const NodesTabKey = 'nodes';

const everything: TabOnTheMap = {};

const railsInFront: TabOnTheMap = {
  own: 'rails',
  fades: ['vehiclePaths', 'flightLines'],
  dimsThePicture: true,
};

const vehiclePathsInFront: TabOnTheMap = {
  own: 'vehiclePaths',
  fades: ['rails', 'flightLines'],
  dimsThePicture: true,
};

const onlyBuildings: TabOnTheMap = {
  hides: ['belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines'],
};

const tabs = new Map<string | undefined, TabOnTheMap>([
  [TrainsTabKey, railsInFront],
  [RailDesignTabKey, railsInFront],
  [VehiclesTabKey, vehiclePathsInFront],
  [PathDesignTabKey, vehiclePathsInFront],
  [DronesTabKey, { own: 'flightLines', fades: ['rails', 'vehiclePaths'], dimsThePicture: true }],
  ['factories', { ...onlyBuildings, keepsTheLogisticsOfAFactory: true }],
  ['arrangements', onlyBuildings],
  [
    PipeDesignTabKey,
    {
      hides: ['buildings', 'foundations', 'belts', 'rails', 'vehiclePaths', 'flightLines'],
      dimsThePicture: true,
    },
  ],
  [NodesTabKey, { hides: ['buildings', 'belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines'] }],
  [
    'unused',
    {
      fades: ['belts', 'pipes'],
      hides: ['rails', 'vehiclePaths', 'flightLines'],
      dimsThePicture: true,
      listsSupply: 'unused',
    },
  ],
  [
    'unknown',
    {
      fades: ['belts', 'pipes', 'rails', 'vehiclePaths', 'flightLines'],
      dimsThePicture: true,
      listsSupply: 'unknown',
    },
  ],
]);

export function layersByTab(view: LayersByTabView): LayersByTab {
  const { openTab, closed, hasSnapshot, switchedOn } = view;
  const tab = computed(() => {
    const open = hasSnapshot() && !closed() ? (tabs.get(openTab()) ?? everything) : everything;
    return open.own && !switchedOn[open.own]() ? everything : open;
  });
  const keepsTheLogisticsOfTheFactory = computed(
    () => !!tab().keepsTheLogisticsOfAFactory && view.highlightsAFactory(),
  );
  const isSwitchedOff = (layer: Layer) =>
    (layer === 'rails' || layer === 'vehiclePaths' || layer === 'flightLines') &&
    !switchedOn[layer]();
  const strengthOnTheTab = (layer: Layer): Strength => {
    const { fades, hides } = tab();
    if (hides?.includes(layer)) return 'hidden';
    return fades?.includes(layer) ? 'faded' : 'shown';
  };
  const inTheLegend = (layer: Layer) =>
    strengthOnTheTab(layer) === 'shown' ||
    ((layer === 'belts' || layer === 'pipes') && keepsTheLogisticsOfTheFactory());

  return {
    dimsThePicture: computed(() => !!tab().dimsThePicture),
    showsNodes: computed(() => !hasSnapshot() || openTab() === NodesTabKey),
    listsSupply: computed(() => tab().listsSupply ?? null),
    keepsTheLogisticsOfTheFactory,
    strength: (layer) => (isSwitchedOff(layer) ? 'hidden' : strengthOnTheTab(layer)),
    offersSwitch: (layer) => strengthOnTheTab(layer) !== 'hidden',
    inTheLegend,
    logisticsInTheLegend: computed(() => {
      if (inTheLegend('belts')) return 'Splitter, lift, storage';
      if (inTheLegend('buildings')) return 'Storage';
      return inTheLegend('pipes') ? 'Pump, junction, valve' : null;
    }),
  };
}
