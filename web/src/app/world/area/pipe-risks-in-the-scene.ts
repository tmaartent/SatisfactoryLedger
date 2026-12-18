import {
  computed,
  effect,
  linkedSignal,
  ResourceRef,
  signal,
  Signal,
  untracked,
  WritableSignal,
} from '@angular/core';
import * as THREE from 'three';

import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { DesignRisksResponse } from '../../api/models/design-risks-response';
import { WorldMapResponse } from '../../api/models/world-map-response';
import { loaded } from '../../shared/loaded';
import {
  DesignRiskListing,
  designRiskListing,
  DesignRiskNames,
  designRiskNames,
} from '../design-risks/design-risk-list';
import { storedDesignRisks } from '../design-risks/stored-design-risks';
import { DesignRiskCount } from '../findings-summary';
import { Stage } from '../stage/stage';
import { Position } from '../../shared/display';
import { Area, risksStandingIn, toScene } from './area-model';
import { SeeIn3dChoice } from './see-in-3d';
import { designRiskHighlights, DesignRiskHighlights, RiskPieces } from './design-risk-highlights';

export interface PipeRisksInTheScene {
  readonly answer: ResourceRef<DesignRisksResponse | undefined>;
  readonly listing: Signal<DesignRiskListing>;
  readonly names: Signal<DesignRiskNames>;
  readonly count: Signal<DesignRiskCount>;
  readonly showUnconnected: WritableSignal<boolean>;
  readonly unticked: WritableSignal<ReadonlySet<DesignRiskKind>>;
  readonly focused: WritableSignal<DesignRiskResponse | null>;
  choose(choice: PipeDesignChoice): void;
  attach(stage: Pick<Stage, 'scene'>): void;
  dispose(): void;
}

export type PipeDesignChoice = Pick<
  Extract<SeeIn3dChoice, { tab: 'pipe-design' }>,
  'kind' | 'piece'
>;

export interface PipeRisksView {
  snapshot: () => { id: string } | undefined;
  world: ResourceRef<WorldMapResponse | undefined>;
  buildingName: (className: string) => string;
  area: () => Area;
  buildings: () => RiskPieces['buildings'];
  openTab: () => string | undefined;
  defining: () => boolean;
  areaFramed: () => boolean;
  frame: (box: THREE.Box3) => void;
}

const PipeDesignTab = 'pipe-design';

export function pipeRisksInTheScene(view: PipeRisksView): PipeRisksInTheScene {
  const answer = storedDesignRisks(view.snapshot, view.world);
  const showUnconnected = signal(false);
  const unticked = signal<ReadonlySet<DesignRiskKind>>(new Set());
  const listing = computed(() =>
    designRiskListing(risksStandingIn(loaded(answer)?.risks ?? [], view.area()), showUnconnected()),
  );
  const focused = linkedSignal<DesignRiskListing, DesignRiskResponse | null>({
    source: listing,
    computation: (now, before) =>
      before?.value && now.listed.includes(before.value) ? before.value : null,
  });
  const lit = computed(() =>
    view.openTab() === PipeDesignTab && !view.defining()
      ? listing().listed.filter((risk) => !unticked().has(risk.kind))
      : [],
  );
  const highlights = new DesignRiskHighlights();
  let framed: DesignRiskResponse | null = null;

  const draw = () => {
    const risks = lit();
    const part = focused();
    const world = loaded(view.world);
    if (!world) return;
    const area = view.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));
    highlights.show(
      designRiskHighlights(risks, part, {
        conveyors: world.conveyors,
        buildings: view.buildings(),
        footprints: world.footprints,
        at,
      }),
    );
    const bounds = highlights.focusedBounds();
    if (!bounds) {
      framed = null;
      return;
    }
    if (!view.areaFramed() || part === framed) return;
    untracked(() => view.frame(bounds));
    framed = part;
  };
  effect(draw);
  const named = signal<PipeDesignChoice | null>(null);
  effect(() => {
    const choice = named();
    const report = loaded(answer);
    if (!choice || !report) return;
    const risk = risksStandingIn(report.risks, untracked(view.area)).find(
      (standing) => standing.kind === choice.kind && standing.piece === choice.piece,
    );
    untracked(() => {
      if (risk?.unconnected) showUnconnected.set(true);
      if (risk) focused.set(risk);
      named.set(null);
    });
  });

  return {
    answer,
    listing,
    names: computed(() => designRiskNames(loaded(view.world), view.buildingName)),
    count: computed(() => {
      if (answer.error()) return 'failed';
      return loaded(answer) ? listing().listed.length : 'pending';
    }),
    showUnconnected,
    unticked,
    focused,
    choose: (choice) => named.set(choice),
    attach: (stage) => {
      stage.scene.add(highlights.layer);
      untracked(draw);
    },
    dispose: () => highlights.dispose(),
  };
}
