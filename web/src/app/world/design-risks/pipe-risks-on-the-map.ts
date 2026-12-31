import { ResourceRef } from '@angular/core';
import * as L from 'leaflet';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { escapeHtml, fromMetres } from '../map/map-model';
import { numberText } from '../risk-number';
import { PipeRisk } from './pipe-design';
import { PipeRiskChoice, pipeRiskChoice } from './pipe-risk-choice';

const DesignRiskDot = 10;
const SameSpotCentimetres = 100;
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

  const popupText = (risk: PipeRisk, title: string): string =>
    [
      `<strong>${escapeHtml(title)}</strong>`,
      ...[
        choice.family.placeOf(risk),
        choice.family.concernsOf(risk),
        ...risk.numbers.map(numberText),
      ]
        .filter((line) => line !== null)
        .map(escapeHtml),
    ].join('<br>');
  const draw = () => {
    const risks = choice.drawn();
    const titles = new Map((choice.report()?.kinds ?? []).map((kind) => [kind.kind, kind.title]));
    markers.clearLayers();
    // A dot sits on its spot; only kinds that share one stand side by side, around it.
    const spotOf = ({ position }: PipeRisk) =>
      [position.x, position.y].map((side) => Math.round(side / SameSpotCentimetres)).join();
    const onSpot = new Map<string, Set<string>>();
    for (const risk of risks) onSpot.set(spotOf(risk), (onSpot.get(spotOf(risk)) ?? new Set()).add(risk.kind));
    for (const risk of risks) {
      const shared = [...onSpot.get(spotOf(risk))!];
      const x = (shared.indexOf(risk.kind) - (shared.length - 1) / 2) * DesignRiskDot;
      const title = titles.get(risk.kind) ?? risk.kind;
      L.marker(fromMetres(risk.position), {
        icon: L.divIcon({
          html: `<span style="background-color: ${choice.family.colourOf(risk.kind)}"></span>`,
          className: 'design-risk',
          iconSize: [DesignRiskDot, DesignRiskDot],
          iconAnchor: [DesignRiskDot / 2 - x, DesignRiskDot / 2],
        }),
        title,
      })
        .bindPopup(popupText(risk, title), {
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
