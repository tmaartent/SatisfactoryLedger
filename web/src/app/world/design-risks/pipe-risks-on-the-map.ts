import { ResourceRef } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { fromMetres } from '../map/map-model';
import { designRiskPopup, pipeDesignLooks } from './design-risk-list';
import { PipeRiskChoice, pipeRiskChoice } from './pipe-risk-choice';

const DesignRiskDot = 10;
const AutoPanMargin = 5;
const ClearOfTheAreaButton = 64;

export interface PipeRisksOnTheMap {
  readonly choice: PipeRiskChoice;
  placeOf(piece: string): [number, number] | null;
  attach(map: L.Map): void;
}

export function pipeRisksOnTheMap(
  params: () => { id: string } | undefined,
  openTab: () => string | undefined,
  world: ResourceRef<WorldMapResponse | undefined>,
  buildingName: (className: string) => string,
): PipeRisksOnTheMap {
  const markers = L.layerGroup();
  const choice = pipeRiskChoice({ snapshot: params, openTab, world, buildingName });

  const draw = () => {
    const risks = choice.drawn();
    const titles = new Map((choice.report()?.kinds ?? []).map((kind) => [kind.kind, kind.title]));
    markers.clearLayers();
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
        .bindPopup(designRiskPopup(risk, title, buildingName), {
          autoPanPaddingTopLeft: [AutoPanMargin, ClearOfTheAreaButton],
        })
        .addTo(markers);
    }
  };
  const layer = layerOnTheMap({ add: (map) => markers.addTo(map), draws: [draw] });

  return {
    choice,
    placeOf: (piece) => {
      const risk = choice.report()?.risks.find((found) => found.piece === piece);
      return risk ? fromMetres(risk.position) : null;
    },
    attach: layer.attach,
  };
}
