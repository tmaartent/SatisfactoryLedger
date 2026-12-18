import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  resource,
  signal,
  untracked,
  viewChild,
  TemplateRef,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSliderModule } from '@angular/material/slider';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import * as THREE from 'three';

import { Api } from '../../api/api';
import { analyseSnapshot } from '../../api/fn/world/analyse-snapshot';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { getWorldMap } from '../../api/fn/world/get-world-map';
import { previewFactory } from '../../api/fn/world/preview-factory';
import { FootprintDocument } from '../../api/models/footprint-document';
import { DronePortFinding } from '../../api/models/drone-port-finding';
import { GeneratorFinding } from '../../api/models/generator-finding';
import { MapHeadLift } from '../../api/models/map-head-lift';
import { MachineFinding } from '../../api/models/machine-finding';
import { MapConveyor } from '../../api/models/map-conveyor';
import { PipeFlowFinding } from '../../api/models/pipe-flow-finding';
import { CatalogNames } from '../../shared/catalog-names';
import { megawatts, percent, perMinute, positionInMetres } from '../../shared/display';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { LimitFacts, LimitParts, limitParts } from '../limit-text';
import {
  contentEntries,
  Contents,
  conveyorColours,
  headLiftLook,
  describeDronePort,
  describePipeFlow,
  statusColours,
  statusLabels,
  MachineStatus,
} from '../map/map-model';
import { tubeGeometry } from './box-geometry';
import {
  Area,
  areaAround,
  buildingBoxes,
  inArea,
  attachmentArrows,
  sampleCurve3d,
} from './area-model';
import { disposeGeometry, ScreenPoint, Stage } from '../stage/stage';
import { PipeDesignTab } from '../design-risks/pipe-design-tab';
import { RailDesignTab } from '../rails/rail-design-tab';
import { RailRiskDetails } from '../rails/rail-risk-details';
import { TrainsTab } from '../rails/trains-tab';
import { DesignRiskCount } from '../findings-summary';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { framingDistance } from './framing';
import { coveredBySidebar } from '../map/visible-part';
import { Explainer } from '../explain/explainer';
import { FactoryDeletion } from '../factory-deletion';
import { FactoryDraft, ownDraftOrThePages } from '../factory-draft';
import { factoriesInArea, factoriesOf, machineOwners, OutlinedFactory } from './factory-outlines';
import { AreaBuilding, areaInTheScene } from './area-in-the-scene';
import { pipeRisksInTheScene } from './pipe-risks-in-the-scene';
import { railsInTheScene } from './rails-in-the-scene';
import { choiceFrom } from './see-in-3d';
import {
  choicesTop,
  choosableAsFactoryMachine,
  isTap,
  rectBetween,
  ScreenRect,
  SeenBox,
  SeenRange,
  cardPlace,
  inBox,
} from './selection';
import { GameIcon } from '../../shared/game-icon';
import { loaded } from '../../shared/loaded';

const factoryViewMarginCentimetres = 1500;

const FocusedPartMinimumAcrossMetres = 45;

const RiskCardWidthPixels = 280;

@Component({
  selector: 'app-area-page',
  imports: [
    GameIcon,
    NgTemplateOutlet,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatSliderModule,
    PipeDesignTab,
    RailDesignTab,
    RailRiskDetails,
    TrainsTab,
    SidebarTab,
  ],
  providers: [ownDraftOrThePages],
  templateUrl: './area-page.html',
  styleUrl: './area-page.scss',
})
export class AreaPage {
  private readonly api = inject(Api);
  private readonly factoryDeletion = inject(FactoryDeletion);
  protected readonly draft = inject(FactoryDraft);
  protected readonly names = inject(CatalogNames);
  protected readonly explainer = inject(Explainer);
  private readonly sidebar = inject(SidebarTabs);

  readonly id = input.required<string>();
  readonly x0 = input<string>();
  readonly y0 = input<string>();
  readonly x1 = input<string>();
  readonly y1 = input<string>();
  readonly factory = input<string>();
  readonly embedded = input(false);
  readonly infoTop = input<TemplateRef<unknown> | null>(null);

  protected readonly legendOpen = signal(false);
  protected readonly troubleColour = conveyorColours.bottleneck;
  protected readonly statusLegend = (
    ['none', 'starved', 'outputBlocked', 'noRecipe'] satisfies MachineStatus[]
  ).map((status) => ({
    status,
    label: statusLabels[status],
    colour: statusColours[status],
  }));

  protected readonly area = computed<Area>(() => {
    const factoryId = this.factory();
    if (factoryId === undefined)
      return {
        x0: Number(this.x0()),
        y0: Number(this.y0()),
        x1: Number(this.x1()),
        y1: Number(this.y1()),
      };
    const members = new Set(this.factoryMachines());
    const world = loaded(this.world);
    const footprints = new Map(
      world?.footprints.map((footprint): [string, FootprintDocument] => [footprint.id, footprint]),
    );
    const corners = [...(world?.machines ?? []), ...(world?.consumers ?? [])]
      .filter((b) => members.has(b.id))
      .flatMap((b) => buildingBoxes(b, footprints).flat());
    return areaAround(corners, factoryViewMarginCentimetres) ?? { x0: 0, y0: 0, x1: 0, y1: 0 };
  });

  private readonly factoryMachines = computed(() => {
    const factoryId = this.factory();
    return factoryId === undefined
      ? []
      : (loaded(this.factories)
          ?.find((trace) => trace.factoryId === factoryId)
          ?.machines.map((m) => m.id) ?? []);
  });
  private readonly factoryParts = resource({
    params: () =>
      this.factoryMachines().length > 0
        ? { id: this.id(), body: { machines: this.factoryMachines() } }
        : undefined,
    loader: ({ params }) => this.api.invoke(previewFactory, params),
  });
  private readonly connected = computed(() => {
    const parts = loaded(this.factoryParts);
    return parts ? new Set(parts.connected) : null;
  });

  protected readonly snapshot = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getSnapshot, params),
  });
  protected readonly world = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getWorldMap, params),
  });
  protected readonly analysis = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params, abortSignal }) =>
      whenAnalysed(() => this.api.invoke$Response(analyseSnapshot, params), abortSignal),
  });
  protected readonly problem = problemMessage;
  protected readonly loaded = loaded;

  protected readonly buildings = computed<AreaBuilding[]>(() => {
    const world = loaded(this.world);
    const area = this.area();
    if (!world) return [];
    return [
      ...world.machines.map((m) => ({ ...m, kind: 'machine' as const })),
      ...world.providers.map((p) => ({ ...p, kind: 'provider' as const })),
      ...world.logistics.map((l) => ({ ...l, kind: 'logistics' as const })),
      ...world.consumers.map((c) => ({ ...c, kind: 'consumer' as const })),
    ].filter((b) => inArea(b.position, area));
  });
  protected readonly machineCount = computed(
    () => this.buildings().filter((b) => b.kind === 'machine').length,
  );

  private readonly findings = computed(() => {
    const analysis = loaded(this.analysis);
    const all: (MachineFinding | GeneratorFinding)[] = [
      ...(analysis?.machines ?? []),
      ...(analysis?.generators ?? []),
    ];
    return new Map(all.map((finding) => [finding.id, finding]));
  });

  protected readonly factories = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(traceFactories, params),
  });
  private readonly owners = computed(() => machineOwners(loaded(this.factories) ?? []));
  protected readonly factoriesShown = computed(() =>
    factoriesInArea(loaded(this.factories) ?? [], new Set(this.buildings().map((b) => b.id))),
  );

  private readonly riskTabOpen = computed(() =>
    ['pipe-design', 'rail-design', 'trains'].includes(this.sidebar.current()?.key ?? ''),
  );

  protected readonly selected = signal<AreaBuilding | null>(null);
  protected readonly selectedFinding = computed(() => {
    const building = this.selected();
    return building ? this.findings().get(building.id) : undefined;
  });
  protected readonly selectedDronePort = computed(() => {
    const building = this.selected();
    const ports = loaded(this.analysis)?.dronePorts ?? [];
    return building ? ports.find((port) => port.id === building.id) : undefined;
  });
  protected readonly selectedConveyor = signal<MapConveyor | null>(null);
  private readonly bottlenecks = computed(
    () =>
      new Map(
        (loaded(this.analysis)?.bottlenecks ?? []).map((bottleneck) => [bottleneck.id, bottleneck]),
      ),
  );
  protected readonly selectedBottleneck = computed(() => {
    const conveyor = this.selectedConveyor();
    return conveyor ? this.bottlenecks().get(conveyor.id) : undefined;
  });
  protected readonly selectedPipeFlow = computed(() => {
    const conveyor = this.selectedConveyor();
    const flows = loaded(this.analysis)?.pipeFlows ?? [];
    return conveyor ? flows.find((flow) => flow.id === conveyor.id) : undefined;
  });
  protected readonly headLiftColour = conveyorColours.headLift;
  private readonly glowing = computed(() =>
    this.draft.defining() ? null : (this.selected()?.id ?? null),
  );
  protected readonly clickedMachine = computed(() => {
    const building = this.selected();
    return choosableAsFactoryMachine(building) ? building : null;
  });
  protected readonly selectedOwner = computed(() => {
    const building = this.selected();
    return building ? this.owners().get(building.id) : undefined;
  });
  protected readonly selectedOwners = computed(() => {
    const owner = this.selectedOwner();
    return owner ? factoriesOf(owner) : [];
  });

  private readonly selectionLayer = new THREE.Group();
  protected readonly dragBox = signal<ScreenRect | null>(null);
  protected readonly boxing = signal(false);
  protected readonly drawnBox = signal<ScreenRect | null>(null);
  protected readonly choicesAt = signal(0);

  protected readonly percent = percent;
  protected readonly perMinute = perMinute;
  protected readonly megawatts = megawatts;
  protected readonly position = positionInMetres;

  private readonly element = viewChild.required<ElementRef<HTMLElement>>('stage');
  private stage?: Stage;
  private sidebarResizing?: ResizeObserver;
  protected readonly inTheScene = areaInTheScene({
    world: () => loaded(this.world),
    area: this.area,
    buildings: this.buildings,
    findings: this.findings,
    owners: this.owners,
    connected: this.connected,
    bottlenecks: () => new Set(this.bottlenecks().keys()),
    glowing: this.glowing,
    chosen: this.draft.chosen,
    preview: () => loaded(this.draft.preview),
    frame: (box, minimumAcross) => this.stage && this.frameBox(this.stage, box, minimumAcross),
    railBounds: () => this.rails.bounds(),
  });
  protected readonly pipeRisks = pipeRisksInTheScene({
    snapshot: () => ({ id: this.id() }),
    world: this.world,
    buildingName: (className) => this.names.building(className),
    area: this.area,
    buildings: this.buildings,
    openTab: () => this.sidebar.current()?.key,
    defining: this.draft.defining,
    areaFramed: this.inTheScene.framed,
    frame: (box) => this.stage && this.frameBox(this.stage, box, FocusedPartMinimumAcrossMetres),
  });
  readonly designRiskCount = computed<DesignRiskCount | null>(() =>
    loaded(this.world) && loaded(this.factories) ? this.pipeRisks.count() : null,
  );
  protected readonly rails = railsInTheScene({
    snapshot: () => ({ id: this.id() }),
    shapes: () => loaded(this.world)?.rails,
    footprints: () => loaded(this.world)?.footprints,
    area: this.area,
    factoryView: () => this.factory() !== undefined,
    openTab: () => this.sidebar.current()?.key,
    frame: (box) => this.stage && this.frameBox(this.stage, box, FocusedPartMinimumAcrossMetres),
    areaFramed: this.inTheScene.framed,
    defining: this.draft.defining,
    clips: this.inTheScene.clips,
  });

  constructor() {
    this.draft.within({
      snapshotId: this.id,
      world: computed(() => loaded(this.snapshot)?.sessionName),
      factories: computed(() => loaded(this.factories)),
    });
    effect(() => {
      if (this.draft.defining()) untracked(() => this.showStepsBeside());
      else if (untracked(this.boxing)) untracked(() => this.toggleBoxing());
    });
    this.draft.saved$.pipe(takeUntilDestroyed()).subscribe(() => {
      this.factories.reload();
      if (!this.embedded()) this.sidebar.show('factories');
    });

    afterNextRender(() => this.start());
    const choice = choiceFrom(inject(ActivatedRoute).snapshot.queryParams);
    if (choice) {
      this.sidebar.show(choice.tab);
      if (choice.tab === 'pipe-design') this.pipeRisks.choose(choice);
      else if (choice.tab === 'info') this.selectConveyor(choice.piece);
      else this.rails.choose(choice);
    }
    this.sidebar.closeWhereItCovers();
    inject(DestroyRef).onDestroy(() => this.stop());

    effect(() => this.drawSelectedConveyor());
    effect(() => this.drawAttachmentArrows());
  }

  private selectConveyor(id: string): void {
    let framed = false;
    effect(() => {
      const world = loaded(this.world);
      if (framed || !world) return;
      const conveyor = world.conveyors.find((found) => found.id === id) ?? null;
      untracked(() => this.selectedConveyor.set(conveyor));
      if (!conveyor || !this.inTheScene.framed() || !this.stage) return;
      framed = true;
      const bounds = new THREE.Box3().setFromPoints(
        sampleCurve3d(conveyor.curve).map((p) => this.inTheScene.at(p)),
      );
      this.frameBox(this.stage, bounds, FocusedPartMinimumAcrossMetres);
    });
  }

  showPipeDesign(): void {
    this.sidebar.show('pipe-design');
  }

  private showStepsBeside(): void {
    this.sidebar.show('info');
    this.sidebar.closeWhereItCovers();
  }

  protected async deleteFactory(factory: OutlinedFactory): Promise<void> {
    if (!(await this.factoryDeletion.confirmAndDelete(factory))) return;
    if (this.draft.editing() === factory.factoryId) this.draft.stop();
    this.factories.reload();
  }

  protected toggleBoxing(): void {
    const on = !this.boxing();
    this.boxing.set(on);
    this.letGoOfBox();
    if (this.stage) this.stage.orbiting = !on;
  }

  protected useBox(mode: 'add' | 'remove'): void {
    const box = this.drawnBox();
    if (!box || !this.stage) return;
    this.draft.box(inBox(this.inTheScene.machinesOnScreen(), box), mode);
    this.letGoOfBox();
    this.sidebar.show('info');
  }

  protected letGoOfBox(): void {
    this.drawnBox.set(null);
    this.dragBox.set(null);
  }

  protected why(finding: LimitFacts): LimitParts | null {
    const parts = limitParts(finding);
    return parts.before || parts.items.length > 0 ? parts : null;
  }

  protected statusLabel(finding: { limit: MachineStatus }): string {
    return statusLabels[finding.limit];
  }

  protected dronePort(port: DronePortFinding): string {
    return describeDronePort(port, (item) => this.names.item(item));
  }

  protected pipeFlow(flow: PipeFlowFinding): string {
    return describePipeFlow(flow, (item) => this.names.item(item));
  }

  protected headLift(headLift: MapHeadLift | null | undefined): string {
    return headLift ? headLiftLook(headLift).sentence : '';
  }

  protected entries(contents: Contents): { item: string; count: number }[] {
    return contentEntries(contents);
  }

  private start(): void {
    const element = this.element().nativeElement;
    this.stage = new Stage(element, { far: 20000, canvasFirst: true, clipping: true });
    const sun = new THREE.DirectionalLight(0xffffff, 1.6);
    sun.position.set(60, 140, 90);
    this.inTheScene.attach(this.stage);
    this.stage.scene.add(
      this.selectionLayer,
      new THREE.HemisphereLight(0xffffff, 0x445566, 2.2),
      sun,
    );
    this.pipeRisks.attach(this.stage);
    this.rails.attach(this.stage);
    this.listenForClicks(this.stage);
    this.listenForHover(this.stage);
    this.listenForBoxes(this.stage, element);
    this.followTheSidebar(this.stage, element);
    this.drawAttachmentArrows();
  }

  private followTheSidebar(stage: Stage, element: HTMLElement): void {
    const sidebar = document.querySelector('app-sidebar');
    if (!sidebar) return;
    this.sidebarResizing = new ResizeObserver(() => stage.lookInto(this.seenBox(element)));
    this.sidebarResizing.observe(sidebar);
  }

  private stop(): void {
    this.sidebarResizing?.disconnect();
    this.stage?.dispose();
    this.inTheScene.dispose();
    this.pipeRisks.dispose();
    this.rails.dispose();
  }

  private drawAttachmentArrows(): void {
    const building = this.selected();
    const world = loaded(this.world);
    const defining = this.draft.defining();
    if (!this.stage) return;
    if (defining || !world || !building?.className.startsWith('Build_ConveyorAttachment')) {
      this.stage.showArrows([]);
      return;
    }
    this.stage.showArrows(
      attachmentArrows(building.position, world.conveyors).map((arrow) => ({
        ...arrow,
        at: this.inTheScene.at(arrow.at),
      })),
    );
  }

  private drawSelectedConveyor(): void {
    const conveyor = this.selectedConveyor();
    const defining = this.draft.defining();
    this.selectionLayer.traverse(disposeGeometry);
    this.selectionLayer.clear();
    if (!conveyor || defining || conveyor.curve.length < 2) return;
    this.selectionLayer.add(
      new THREE.Mesh(
        tubeGeometry(conveyor, (p) => this.inTheScene.at(p), 0.15),
        this.highlightTubeMaterial,
      ),
    );
  }

  private frameBox(stage: Stage, box: THREE.Box3, minimumAcross: number): void {
    stage.frame(
      box,
      new THREE.Vector3(1, 0.75, 1.15),
      (size, aspect) =>
        framingDistance(
          { across: Math.max(Math.hypot(size.x, size.z), minimumAcross), high: size.y },
          aspect,
        ),
      this.seenBox(this.element().nativeElement),
    );
  }

  protected readonly riskCardWidth = RiskCardWidthPixels;

  protected readonly cardAt = computed(() => {
    const card = this.rails.card();
    return card && cardPlace(card, this.seenBox(this.element().nativeElement), RiskCardWidthPixels);
  });

  private listenForHover(stage: Stage): void {
    stage.canvas.addEventListener('pointermove', (event) => {
      if (event.pointerType !== 'mouse' || event.buttons !== 0) return;
      const rect = stage.canvas.getBoundingClientRect();
      this.rails.pointAt({
        x: event.clientX - rect.left,
        y: event.clientY - rect.top,
        hits: (among) => stage.hitsAt(event, among),
      });
    });
    const close = () => this.rails.pointAt(null);
    stage.canvas.addEventListener('pointerleave', (event) => {
      if (event.pointerType === 'mouse') close();
    });
    stage.canvas.addEventListener('pointerdown', close);
    stage.canvas.addEventListener('wheel', close, { passive: true });
  }

  private listenForClicks(stage: Stage): void {
    stage.onPress((press) => {
      if (press.pointerType !== 'mouse' && this.rails.pointAt(press)) return;
      const hit = this.inTheScene.hitBy(press);
      const rail = this.rails.hitBy(press);
      if (rail && (!hit || rail.metresFromCamera < hit.metresFromCamera)) {
        this.selected.set(null);
        this.selectedConveyor.set(null);
        rail.pick();
        if (!this.riskTabOpen()) this.sidebar.show('info');
        return;
      }
      this.rails.letGo();
      const building = hit?.building ?? null;
      this.selected.set(building);
      this.selectedConveyor.set(hit?.conveyor ?? null);
      if ((building || this.selectedConveyor()) && !this.riskTabOpen()) this.sidebar.show('info');
      if (choosableAsFactoryMachine(building)) this.draft.choose(building.id);
    });
  }

  private listenForBoxes(stage: Stage, element: HTMLElement): void {
    let start: ScreenPoint | null = null;
    let mode: 'add' | 'remove' | 'offer' = 'add';
    const at = (event: PointerEvent): ScreenPoint => {
      const rect = element.getBoundingClientRect();
      return { x: event.clientX - rect.left, y: event.clientY - rect.top };
    };
    element.addEventListener(
      'pointerdown',
      (event) => {
        if (!this.draft.defining() || event.button !== 0) return;
        if (event.shiftKey || event.altKey) {
          mode = event.altKey ? 'remove' : 'add';
          stage.orbiting = false;
          element.setPointerCapture(event.pointerId);
          event.preventDefault();
        } else if (this.boxing() && event.isPrimary && event.target === stage.canvas) {
          mode = 'offer';
          this.letGoOfBox();
        } else return;
        start = at(event);
      },
      { capture: true },
    );
    element.addEventListener('pointermove', (event) => {
      if (start && event.isPrimary) this.dragBox.set(rectBetween(start, at(event)));
    });
    const letGo = (event: PointerEvent) => {
      if (!start || !event.isPrimary) return;
      const box = rectBetween(start, at(event));
      start = null;
      if (mode === 'offer') {
        if (isTap(box)) this.letGoOfBox();
        else {
          this.choicesAt.set(choicesTop(box, this.seenRange(element)));
          this.drawnBox.set(box);
        }
        return;
      }
      this.dragBox.set(null);
      stage.orbiting = true;
      element.releasePointerCapture(event.pointerId);
      this.draft.box(inBox(this.inTheScene.machinesOnScreen(), box), mode);
    };
    element.addEventListener('pointerup', letGo);
    element.addEventListener('pointercancel', letGo);
  }

  private seenRange(stage: HTMLElement): SeenRange {
    const { top, bottom } = this.seenBox(stage);
    return { top, bottom };
  }

  private seenBox(stage: HTMLElement): SeenBox {
    const rect = stage.getBoundingClientRect();
    const toolbar = document.querySelector('.toolbar')?.getBoundingClientRect().bottom ?? 0;
    const shown = {
      left: rect.left,
      right: rect.right,
      top: Math.max(rect.top, toolbar),
      bottom: Math.min(rect.bottom, window.innerHeight),
    };
    const covered = coveredBySidebar(shown);
    return {
      top: shown.top + covered.top - rect.top,
      bottom: shown.bottom - covered.bottom - rect.top,
      left: shown.left + covered.left - rect.left,
      right: shown.right - covered.right - rect.left,
    };
  }

  private readonly highlightTubeMaterial = new THREE.MeshLambertMaterial({
    color: '#ffffff',
    emissive: '#ffd54f',
    emissiveIntensity: 0.6,
    side: THREE.DoubleSide,
    clippingPlanes: this.inTheScene.clips,
  });
}
