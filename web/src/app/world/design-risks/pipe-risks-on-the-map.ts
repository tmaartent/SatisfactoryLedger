import { computed, effect, ResourceRef, untracked } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { fromMetres } from '../map/map-model';
import { designRiskPopup, pipeDesignLooks } from './design-risk-list';
import { PipeRiskChoice, pipeRiskChoice } from './pipe-risk-choice';

const PipeDesignTab = 'pipe-design';
const DesignRiskDot = 10;
const AutoPanMargin = 5;
const ClearOfTheAreaButton = 64;

export interface PipeRisksOnTheMap {
  readonly choice: PipeRiskChoice;
  attach(map: L.Map): void;
}

export function pipeRisksOnTheMap(
  params: () => { id: string } | undefined,
  openTab: () => string | undefined,
  world: ResourceRef<WorldMapResponse | undefined>,
  buildingName: (className: string) => string,
): PipeRisksOnTheMap {
  const layer = L.layerGroup();
  const choice = pipeRiskChoice({ snapshot: params, world, buildingName });
  const onTheMap = computed(() => (openTab() === PipeDesignTab ? choice.shown() : []));
  let map: L.Map | undefined;

  const draw = () => {
    const risks = onTheMap();
    const titles = new Map((choice.report()?.kinds ?? []).map((kind) => [kind.kind, kind.title]));
    const riskNames = choice.names();
    if (!map) return;

    layer.clearLayers();
    for (const risk of risks) {
      const { colour, offset } = pipeDesignLooks[risk.kind];
      const title = titles.get(risk.kind) ?? risk.kind;
      L.marker(fromMetres(risk.position), {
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
    choice,
    attach: (target) => {
      map = target;
      layer.addTo(target);
      untracked(draw);
    },
  };
}
