import { computed, effect, ResourceRef, signal, Signal, untracked } from '@angular/core';
import * as THREE from 'three';

import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import { PipeRiskChoice, pipeRiskChoice } from '../design-risks/pipe-risk-choice';
import { DesignRiskCount } from '../findings-summary';
import { listedRisks } from '../risks/design-listing';
import { Position } from '../../shared/display';
import { Shown } from '../shown/what-is-shown';
import { Area, middleOf, risksStandingIn, toScene } from './area-model';
import { Cuts } from './cuts';
import { LitInTheScene, SceneLayer } from './layers-in-the-scene';
import { SeeIn3dChoice } from './see-in-3d';
import { designRiskHighlights, DesignRiskHighlights, RiskPieces } from './design-risk-highlights';

export interface PipeRisksInTheScene {
  readonly choice: PipeRiskChoice;
  readonly count: Signal<DesignRiskCount>;
  readonly layer: SceneLayer;
  choose(requested: PipeDesignRequest): void;
}

export type PipeDesignRequest = Pick<
  Extract<SeeIn3dChoice, { tab: 'pipe-design' }>,
  'kind' | 'piece'
>;

export interface PipeRisksView {
  snapshot: () => { id: string } | undefined;
  world: ResourceRef<WorldMapResponse | undefined>;
  buildingName: (className: string) => string;
  area: () => Area;
  buildings: () => RiskPieces['buildings'];
  shown: () => Shown;
  cuts: Pick<Cuts, 'lit'>;
  openTab: () => string | undefined;
  defining: () => boolean;
}

export function pipeRisksInTheScene(view: PipeRisksView): PipeRisksInTheScene {
  const choice = pipeRiskChoice({
    snapshot: view.snapshot,
    openTab: view.openTab,
    world: view.world,
    buildingName: view.buildingName,
    kept: (risks) => risksStandingIn(risks, view.area()),
  });
  const lit = computed(() => (view.defining() ? [] : choice.drawn()));
  const highlights = new DesignRiskHighlights(view.cuts);
  const litFocused = signal<LitInTheScene | null>(null);
  effect(() => {
    const risks = lit();
    const part = choice.lit()?.risk ?? null;
    const world = loaded(view.world);
    if (!world) return;
    const area = view.area();
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middleOf(area)));
    highlights.show(
      designRiskHighlights(risks, part, {
        conveyors: world.conveyors,
        buildings: view.buildings(),
        footprints: world.footprints,
        at,
      }),
      untracked(view.shown),
    );
    const bounds = highlights.focusedBounds();
    litFocused.set(part && bounds ? { what: part, bounds, pointerOver: [] } : null);
  });

  effect(() => highlights.leaveOnly(view.shown()));

  return {
    choice,
    count: computed(() => {
      if (choice.failed() !== null) return 'failed';
      const report = choice.report();
      return report ? listedRisks(report, choice.showUnused()).length : 'pending';
    }),
    choose: ({ kind, piece }) => choice.choose({ kind, sitsAt: piece }),
    layer: { drawing: [highlights], lit: litFocused },
  };
}
