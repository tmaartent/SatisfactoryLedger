import { ResourceRef } from '@angular/core';
import * as L from 'leaflet';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { layerOnTheMap } from '../map/layer-on-the-map';
import { escapeHtml, fromMetres } from '../map/map-model';
import { ShownFromAbove } from '../shown/what-is-shown';
import { inCentimetres } from '../area/area-model';
import { numberText } from '../risk-number';
import { PipeRisk } from './pipe-design';
import { PipeRiskChoice, pipeRiskChoice } from './pipe-risk-choice';

const DesignRiskDot = 10;
const AutoPanMargin = 5;
const ClearOfTheAreaButton = 64;

const dotOffsets: Record<DesignRiskKind, [x: number, y: number]> = {
  pumpWithoutPower: [-15, -10],
  pumpBuiltBackwards: [-5, -10],
  valveBuiltBackwards: [5, -10],
  buffersInARow: [15, -10],
  splitWithAnUnlimitedBranch: [-15, 0],
  nearTheLimit: [-5, 0],
  shortOfHeadLift: [15, 20],
  bufferTooHighToFill: [5, 0],
  fullLineWithNoLoopBack: [15, 0],
  feedPipeBelowTheInput: [-15, 10],
  bufferOnAGasLine: [-5, 10],
  secondaryOutputNotAtTheBottom: [5, 10],
  secondaryOutputFedBack: [15, 10],
  machinesPastAHeapServedLast: [0, 20],
  pumpThatLiftsNothing: [-15, 20],
  pumpOnAGasLine: [-5, 20],
};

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
  shown: () => ShownFromAbove,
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
    const { building: isShown } = shown();
    const risks = choice
      .drawn()
      .filter(({ piece, position }) => isShown({ id: piece, position: inCentimetres(position) }));
    const titles = new Map((choice.report()?.kinds ?? []).map((kind) => [kind.kind, kind.title]));
    markers.clearLayers();
    for (const risk of risks) {
      const [x, y] = dotOffsets[risk.kind];
      const title = titles.get(risk.kind) ?? risk.kind;
      L.marker(fromMetres(risk.position), {
        icon: L.divIcon({
          html: `<span style="background-color: ${choice.family.colourOf(risk.kind)}"></span>`,
          className: 'design-risk',
          iconSize: [DesignRiskDot, DesignRiskDot],
          iconAnchor: [DesignRiskDot / 2 - x, DesignRiskDot / 2 - y],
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
