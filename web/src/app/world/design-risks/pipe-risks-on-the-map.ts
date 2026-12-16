import {
  computed,
  effect,
  ResourceRef,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as L from 'leaflet';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import {
  DesignRiskListing,
  designRiskListing,
  DesignRiskNames,
  designRiskNames,
  designRiskPopup,
  pipeDesignLooks,
} from './design-risk-list';
import { storedDesignRisks } from './stored-design-risks';

const PipeDesignTab = 'pipe-design';
const DesignRiskDot = 10;
const AutoPanMargin = 5;
const ClearOfTheAreaButton = 64;

export interface PipeRisksOnTheMap {
  readonly answer: ResourceRef<DesignRisksResponse | undefined>;
  readonly listing: Signal<DesignRiskListing>;
  readonly names: Signal<DesignRiskNames>;
  readonly showUnconnected: WritableSignal<boolean>;
  readonly unticked: WritableSignal<ReadonlySet<DesignRiskKind>>;
  attach(map: L.Map): void;
}

export function pipeRisksOnTheMap(
  params: () => { id: string } | undefined,
  openTab: () => string | undefined,
  world: ResourceRef<WorldMapResponse | undefined>,
  buildingName: (className: string) => string,
): PipeRisksOnTheMap {
  const layer = L.layerGroup();
  const answer = storedDesignRisks(params, world);
  const showUnconnected = signal(false);
  const unticked = signal<ReadonlySet<DesignRiskKind>>(new Set());
  const listing = computed(() => designRiskListing(loaded(answer)?.risks ?? [], showUnconnected()));
  const names = computed(() => designRiskNames(loaded(world), buildingName));
  const onTheMap = computed(() =>
    openTab() === PipeDesignTab
      ? listing().listed.filter((risk) => !unticked().has(risk.kind))
      : [],
  );
  let map: L.Map | undefined;

  const draw = () => {
    const risks = onTheMap();
    const titles = new Map((loaded(answer)?.kinds ?? []).map((kind) => [kind.kind, kind.title]));
    const riskNames = names();
    if (!map) return;

    layer.clearLayers();
    for (const risk of risks) {
      const { colour, offset } = pipeDesignLooks[risk.kind];
      const title = titles.get(risk.kind) ?? risk.kind;
      L.marker([-risk.position.y, risk.position.x], {
        icon: L.divIcon({
          html: `<span style="background-color: ${colour}"></span>`,
          className: 'design-risk',
          iconSize: [DesignRiskDot, DesignRiskDot],
          iconAnchor: [DesignRiskDot / 2 - offset[0], DesignRiskDot / 2 - offset[1]],
        }),
        title,
      })
        .bindPopup(designRiskPopup(risk, title, riskNames), {
          autoPanPaddingTopLeft: [AutoPanMargin, ClearOfTheAreaButton],
        })
        .addTo(layer);
    }
  };
  effect(draw);

  return {
    answer,
    listing,
    names,
    showUnconnected,
    unticked,
    attach: (target) => {
      map = target;
      layer.addTo(target);
      untracked(draw);
    },
  };
}
