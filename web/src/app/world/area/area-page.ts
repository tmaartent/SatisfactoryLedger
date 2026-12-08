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
import { RouterLink } from '@angular/router';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { Api } from '../../api/api';
import { analyseSnapshot } from '../../api/fn/world/analyse-snapshot';
import { getSnapshot } from '../../api/fn/world/get-snapshot';
import { traceFactories } from '../../api/fn/world/trace-factories';
import { getWorldMap } from '../../api/fn/world/get-world-map';
// PROTOTYPE (#218): design risks in the 3D view
import { getDesignRisks } from '../../api/fn/world/get-design-risks';
import { DesignRiskKind } from '../../api/models/design-risk-kind';
import { DesignRiskKindResponse } from '../../api/models/design-risk-kind-response';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import {
  designRiskLooks,
  machineSummary,
  numberText,
  placementTexts,
} from '../map/design-risk-list';
import { previewFactory } from '../../api/fn/world/preview-factory';
import { FootprintDocument } from '../../api/models/footprint-document';
import { DronePortFinding } from '../../api/models/drone-port-finding';
import { GeneratorFinding } from '../../api/models/generator-finding';
import { MachineFinding } from '../../api/models/machine-finding';
import { MapConveyor } from '../../api/models/map-conveyor';
import { PipeFlowFinding } from '../../api/models/pipe-flow-finding';
import { CatalogNames } from '../../shared/catalog-names';
import { megawatts, percent, perMinute, Position, positionInMetres } from '../../shared/display';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { LimitFacts, LimitParts, limitParts } from '../limit-text';
import {
  contentEntries,
  Contents,
  conveyorColours,
  describeHeadLift,
  describeDronePort,
  describePipeFlow,
  statusColours,
  statusLabels,
  MachineStatus,
} from '../map/map-model';
import { boxGeometry } from './box-geometry';
import {
  Area,
  areaAround,
  buildingBoxes,
  curveInArea,
  inArea,
  attachmentArrows,
  sampleCurve3d,
  toScene,
  tubeColour,
} from './area-model';
import { disposeGeometry, ScreenPoint, Stage } from '../stage/stage';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { framingDistance, pointsToFrame } from './framing';
import { coveredBySidebar } from '../map/visible-part';
import { Explainer } from '../explain/explainer';
import { FactoryDeletion } from '../factory-deletion';
import { FactoryDraft, ownDraftOrThePages } from '../factory-draft';
import { factoriesInArea, factoriesOf, machineOwners, OutlinedFactory } from './factory-outlines';
import { handoverPoint } from './factory-preview';
import { pieceAt, pieceStarts } from './merged-pieces';
import {
  choicesTop,
  choosableAsFactoryMachine,
  isTap,
  rectBetween,
  ScreenRect,
  SeenRange,
  inBox,
} from './selection';
import { GameIcon } from '../../shared/game-icon';
import { loaded } from '../../shared/loaded';

interface AreaBuilding {
  id: string;
  className: string;
  kind: 'machine' | 'provider' | 'logistics' | 'consumer';
  position: Position;
  yaw: number;
  recipe?: string | null;
  inputContents?: Record<string, number> | null;
  outputContents?: Record<string, number> | null;
  contents?: Record<string, number> | null;
  isGenerator?: boolean;
}

const factoryViewMarginCentimetres = 1500;

const UnconnectedToFactoryOpacity = 0.18;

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

  // PROTOTYPE (#218): the design risks whose piece is in this area, lit up while the tab is open
  protected readonly designRisks = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(getDesignRisks, params),
  });
  protected readonly risksHere = computed(() => {
    const area = this.area();
    return (loaded(this.designRisks)?.risks ?? []).filter((risk) => inArea(this.riskAt(risk), area));
  });
  protected readonly riskGroups = computed(() =>
    (loaded(this.designRisks)?.kinds ?? [])
      .map((kind) => ({ kind, risks: this.risksHere().filter((r) => r.kind === kind.kind) }))
      .filter((group) => group.risks.length > 0),
  );
  protected readonly riskKindsClean = computed(() =>
    (loaded(this.designRisks)?.kinds ?? []).filter(
      (kind) => !this.risksHere().some((r) => r.kind === kind.kind),
    ),
  );
  protected readonly untickedRisks = signal<ReadonlySet<DesignRiskKind>>(new Set());
  protected readonly openedRiskKind = signal<DesignRiskKind | null>(null);
  protected readonly focusedRisk = signal<DesignRiskResponse | null>(null);
  protected readonly riskLooks = designRiskLooks;
  private readonly riskLayer = new THREE.Group();
  // A design risk's position is in metres; the map's in centimetres.
  private riskAt(risk: DesignRiskResponse): Position {
    return { x: risk.position.x * 100, y: risk.position.y * 100, z: risk.position.z * 100 };
  }
  private readonly riskMarker = new THREE.SphereGeometry(1.6, 16, 12);

  protected toggleRiskKind(kind: DesignRiskKind): void {
    this.untickedRisks.update((all) => {
      const next = new Set(all);
      if (next.has(kind)) next.delete(kind);
      else next.add(kind);
      return next;
    });
  }

  protected openRiskKind(kind: DesignRiskKind): void {
    this.openedRiskKind.update((open) => (open === kind ? null : kind));
  }

  protected riskDetails(risk: DesignRiskResponse): string {
    const placement = risk.placement ? [placementTexts[risk.placement]] : [];
    return [...risk.numbers.map(numberText), ...placement].join(' · ');
  }

  protected riskMachines(risk: DesignRiskResponse): string {
    return machineSummary(risk.machines, (c) => this.names.building(c));
  }

  protected riskPieceName(risk: DesignRiskResponse): string {
    const world = loaded(this.world);
    const conveyor = world?.conveyors.find((c) => c.id === risk.piece);
    if (conveyor) return this.names.building(conveyor.className);
    const building = this.buildings().find((b) => b.id === risk.piece);
    return building ? this.names.building(building.className) : 'Piece';
  }

  protected kindText(kind: DesignRiskKindResponse): string {
    return `${kind.title} · p. ${kind.pages}`;
  }

  protected focusRisk(risk: DesignRiskResponse): void {
    const world = loaded(this.world);
    const stage = this.stage;
    if (!world || !stage) return;
    this.focusedRisk.set(risk);
    const area = this.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));
    const conveyor = world.conveyors.find((c) => c.id === risk.piece);
    this.selectedConveyor.set(null);
    this.selected.set(null);
    const box = new THREE.Box3();
    if (conveyor) for (const point of conveyor.curve) box.expandByPoint(at(point.location));
    box.expandByPoint(at(this.riskAt(risk)));
    stage.frame(box, new THREE.Vector3(1, 0.75, 1.15), (size, aspect) =>
      framingDistance({ across: Math.max(Math.hypot(size.x, size.z), 45), high: size.y }, aspect),
    );
  }

  private drawRisks(): void {
    this.riskLayer.traverse((o) => {
      if (o instanceof THREE.Mesh && o.geometry !== this.riskMarker) o.geometry.dispose();
    });
    this.riskLayer.clear();
    const world = loaded(this.world);
    if (!world || this.sidebar.current()?.key !== 'pipe-design' || this.draft.defining()) return;
    const area = this.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));
    const unticked = this.untickedRisks();
    const focused = this.focusedRisk();
    for (const risk of this.risksHere()) {
      if (unticked.has(risk.kind)) continue;
      const material = this.riskMaterial(designRiskLooks[risk.kind].colour, risk === focused);
      const conveyor = world.conveyors.find((c) => c.id === risk.piece);
      if (conveyor && conveyor.curve.length >= 2)
        this.riskLayer.add(
          Object.assign(new THREE.Mesh(this.tube(conveyor, at, 0.25), material), { renderOrder: 10 }),
        );
      const marker = new THREE.Mesh(this.riskMarker, material);
      marker.renderOrder = 10;
      marker.position.copy(at(this.riskAt(risk))).add(new THREE.Vector3(0, 4, 0));
      this.riskLayer.add(marker);
    }
  }

  private readonly riskMaterials = new Map<string, THREE.MeshLambertMaterial>();
  private riskMaterial(colour: string, focused: boolean): THREE.MeshLambertMaterial {
    const key = `${colour}${focused ? ':focused' : ''}`;
    let material = this.riskMaterials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        emissive: colour,
        emissiveIntensity: focused ? 0.9 : 0.45,
        side: THREE.DoubleSide,
        // Drawn through whatever stands in front, so a risk is never hidden.
        depthTest: false,
        transparent: true,
        opacity: focused ? 1 : 0.8,
      });
      this.riskMaterials.set(key, material);
    }
    return material;
  }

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

  protected readonly heights = computed(() => {
    const zs = this.buildings().map((b) => b.position.z / 100);
    return zs.length
      ? { low: Math.floor(Math.min(...zs)), high: Math.ceil(Math.max(...zs)) }
      : { low: 0, high: 0 };
  });
  protected readonly cutOff = signal<number | null>(null);

  private readonly owned = computed(() => new Set(loaded(this.draft.preview)?.logistics ?? []));
  private readonly previewLayer = new THREE.Group();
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
  private readonly content = new THREE.Group();
  private readonly materials = new Map<string, THREE.MeshLambertMaterial>();
  private readonly clip = new THREE.Plane(new THREE.Vector3(0, -1, 0), Infinity);
  private readonly bounds = [
    new THREE.Vector3(1, 0, 0),
    new THREE.Vector3(-1, 0, 0),
    new THREE.Vector3(0, 1, 0),
    new THREE.Vector3(0, -1, 0),
    new THREE.Vector3(0, 0, 1),
    new THREE.Vector3(0, 0, -1),
  ].map((normal) => new THREE.Plane(normal, Infinity));
  private readonly clips = [this.clip, ...this.bounds];
  private framed = false;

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
    this.sidebar.closeWhereItCovers();
    inject(DestroyRef).onDestroy(() => this.stop());

    effect(() => this.draw());
    effect(() => this.applyCutOff(this.cutOff()));
    effect(() => this.paint(this.glowing(), this.draft.chosen(), this.owned()));

    effect(() => this.drawPreview());
    effect(() => this.drawSelectedConveyor());
    effect(() => this.drawAttachmentArrows());
    effect(() => this.drawRisks());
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
    this.draft.box(inBox(this.machinesOnScreen(this.stage), box), mode);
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

  protected headLift(toSpare: number | null | undefined): string {
    return toSpare === null || toSpare === undefined ? '' : describeHeadLift(toSpare);
  }

  protected entries(contents: Contents): { item: string; count: number }[] {
    return contentEntries(contents);
  }

  private start(): void {
    const element = this.element().nativeElement;
    this.stage = new Stage(element, { far: 20000, canvasFirst: true, clipping: true });
    const sun = new THREE.DirectionalLight(0xffffff, 1.6);
    sun.position.set(60, 140, 90);
    this.stage.scene.add(
      this.content,
      this.previewLayer,
      this.selectionLayer,
      this.riskLayer,
      new THREE.HemisphereLight(0xffffff, 0x445566, 2.2),
      sun,
    );
    this.listenForClicks(this.stage);
    this.listenForBoxes(this.stage, element);
    this.draw();
    this.drawAttachmentArrows();
  }

  private stop(): void {
    this.stage?.dispose();
    this.content.traverse(disposeGeometry);
    this.materials.forEach((material) => material.dispose());
    this.outlineMaterials.forEach((material) => material.dispose());
  }

  private readonly outlineMaterials = new Map<string, THREE.LineBasicMaterial>();

  private outlineMaterial(colour: string, faded: boolean): THREE.LineBasicMaterial {
    const key = `${colour}${faded ? ':faded' : ''}`;
    let material = this.outlineMaterials.get(key);
    if (!material) {
      material = new THREE.LineBasicMaterial({
        color: colour,
        transparent: faded,
        opacity: faded ? UnconnectedToFactoryOpacity : 1,
      });
      this.outlineMaterials.set(key, material);
    }
    return material;
  }

  private material(colour: string, clipped = false, faded = false): THREE.MeshLambertMaterial {
    const key = `${colour}${clipped ? ':clipped' : ''}${faded ? ':faded' : ''}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        side: THREE.DoubleSide,
        clippingPlanes: clipped ? this.clips : [],
      });
      if (faded)
        Object.assign(material, {
          transparent: true,
          opacity: UnconnectedToFactoryOpacity,
          depthWrite: false,
        });
      this.materials.set(key, material);
    }
    return material;
  }

  private draw(): void {
    const world = loaded(this.world);
    const buildings = this.buildings();
    const findings = this.findings();
    const owners = this.owners();
    const connected = this.connected();
    const faded = (id: string) => connected !== null && !connected.has(id);
    const stage = this.stage;
    if (!stage || !world) return;

    this.content.clear();
    const area = this.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    this.clipToArea(area, middle);
    const footprints = new Map(
      world.footprints.map((footprint): [string, FootprintDocument] => [footprint.id, footprint]),
    );
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));

    for (const building of buildings) {
      const finding = findings.get(building.id);
      const colour = finding
        ? statusColours[finding.limit]
        : building.kind === 'machine'
          ? statusColours.unknown
          : building.kind === 'consumer'
            ? '#ab47bc'
            : '#78909c';
      const boxes = buildingBoxes(building, footprints);
      const geometry = mergeGeometries(boxes.map((box) => boxGeometry(box, at)));
      const material = this.material(colour, false, faded(building.id));
      const mesh = new THREE.Mesh(geometry, material);
      const top = Math.max(...boxes.flat().map((corner) => corner.z)) / 100;
      mesh.userData = { building, material, z: building.position.z / 100, top };
      const owner = owners.get(building.id)?.owner;
      if (owner)
        mesh.add(
          new THREE.LineSegments(
            new THREE.EdgesGeometry(geometry),
            this.outlineMaterial(owner.colour, faded(building.id)),
          ),
        );
      this.content.add(mesh);
    }

    const bottleneckIds = new Set(this.bottlenecks().keys());
    const tubes = new Map<
      string,
      { conveyors: MapConveyor[]; geometries: THREE.BufferGeometry[] }
    >();
    for (const conveyor of world.conveyors) {
      if (conveyor.curve.length < 2 || !curveInArea(conveyor.curve, area)) continue;
      const base = Math.floor(Math.min(...sampleCurve3d(conveyor.curve).map((p) => p.z)) / 100);
      const key = `${tubeColour(conveyor, bottleneckIds)}:${base}:${faded(conveyor.id)}`;
      const group = tubes.get(key) ?? { conveyors: [], geometries: [] };
      group.conveyors.push(conveyor);
      group.geometries.push(this.tube(conveyor, at, 0));
      tubes.set(key, group);
    }
    for (const [key, { conveyors, geometries }] of tubes) {
      const [colour, base, fade] = key.split(':');
      const mesh = new THREE.Mesh(
        mergeGeometries(geometries),
        this.material(colour, true, fade === 'true'),
      );
      const starts = pieceStarts(geometries.map((geometry) => geometry.index!.count / 3));
      mesh.userData = { z: Number(base), conveyors, starts };
      this.content.add(mesh);
    }

    if (!this.framed && this.content.children.length) {
      this.frame(stage, world.conveyors, area, at);
      this.framed = true;
    }

    untracked(() => {
      this.applyCutOff(this.cutOff());
      this.paint(this.glowing(), this.draft.chosen(), this.owned());
    });
  }

  private drawPreview(): void {
    const preview = loaded(this.draft.preview);
    const world = loaded(this.world);
    this.previewLayer.clear();
    if (!preview || !world) return;

    const area = this.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));
    const owned = new Set(preview.logistics);
    const tubes: THREE.BufferGeometry[] = [];
    for (const conveyor of world.conveyors) {
      if (
        !owned.has(conveyor.id) ||
        conveyor.curve.length < 2 ||
        !curveInArea(conveyor.curve, area)
      )
        continue;
      tubes.push(this.tube(conveyor, at, 0.1));
    }
    if (tubes.length > 0)
      this.previewLayer.add(new THREE.Mesh(mergeGeometries(tubes), this.ownedMaterial));

    const conveyors = new Map(world.conveyors.map((conveyor) => [conveyor.id, conveyor]));
    const positions = new Map(this.buildings().map((building) => [building.id, building.position]));
    const lines = [
      [preview.outputs, 'output', this.outputMarker],
      [preview.inputs, 'input', this.inputMarker],
    ] as const;
    for (const [connections, direction, material] of lines) {
      for (const connection of connections) {
        const point = handoverPoint(
          connection,
          direction,
          (id) => conveyors.get(id),
          (id) => positions.get(id),
        );
        if (!point || !inArea(point, area)) continue;
        const marker = new THREE.Mesh(this.markerGeometry, material);
        marker.position.copy(at(point));
        this.previewLayer.add(marker);
      }
    }
  }

  private drawAttachmentArrows(): void {
    const building = this.selected();
    const world = loaded(this.world);
    const area = this.area();
    const defining = this.draft.defining();
    if (!this.stage) return;
    if (defining || !world || !building?.className.startsWith('Build_ConveyorAttachment')) {
      this.stage.showArrows([]);
      return;
    }
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    this.stage.showArrows(
      attachmentArrows(building.position, world.conveyors).map((arrow) => ({
        ...arrow,
        at: new THREE.Vector3(...toScene(arrow.at, middle)),
      })),
    );
  }

  private drawSelectedConveyor(): void {
    const conveyor = this.selectedConveyor();
    const defining = this.draft.defining();
    this.selectionLayer.traverse(disposeGeometry);
    this.selectionLayer.clear();
    if (!conveyor || defining || conveyor.curve.length < 2) return;
    const area = this.area();
    const middle = { x: (area.x0 + area.x1) / 2, y: (area.y0 + area.y1) / 2 };
    const at = (p: Position) => new THREE.Vector3(...toScene(p, middle));
    this.selectionLayer.add(
      new THREE.Mesh(this.tube(conveyor, at, 0.15), this.highlightTubeMaterial),
    );
  }

  private tube(
    conveyor: MapConveyor,
    at: (p: Position) => THREE.Vector3,
    extra: number,
  ): THREE.TubeGeometry {
    const points = sampleCurve3d(conveyor.curve).map(at);
    const radius = (conveyor.kind === 'pipe' ? 0.45 : 0.3) + extra;
    return new THREE.TubeGeometry(
      new THREE.CatmullRomCurve3(points),
      Math.max(2, points.length),
      radius,
      5,
      false,
    );
  }

  private applyCutOff(limit: number | null): void {
    let roof = -Infinity;
    for (const object of this.content.children) {
      object.visible = limit === null || object.userData['z'] <= limit;
      if (object.visible && object.userData['building'])
        roof = Math.max(roof, object.userData['top']);
    }
    this.clip.constant = limit === null ? Infinity : roof;
  }

  private clipToArea(area: Area, middle: { x: number; y: number }): void {
    if (area.z0 === undefined || area.z1 === undefined) {
      this.bounds.forEach((plane) => (plane.constant = Infinity));
      return;
    }
    const [west, floor, north] = toScene({ x: area.x0, y: area.y0, z: area.z0 }, middle);
    const [east, roof, south] = toScene({ x: area.x1, y: area.y1, z: area.z1 }, middle);
    [-west, east, -floor, roof, -north, south].forEach(
      (constant, i) => (this.bounds[i].constant = constant),
    );
  }

  private frame(
    stage: Stage,
    conveyors: MapConveyor[],
    area: Area,
    at: (p: Position) => THREE.Vector3,
  ): void {
    const bounds = new THREE.Box3();
    for (const object of this.content.children)
      if (object.userData['building']) bounds.expandByObject(object);
    if (bounds.isEmpty())
      for (const point of pointsToFrame(
        conveyors.map((conveyor) => conveyor.curve),
        area,
      ))
        bounds.expandByPoint(at(point));
    stage.frame(bounds, new THREE.Vector3(1, 0.75, 1.15), (size, aspect) =>
      framingDistance({ across: Math.max(Math.hypot(size.x, size.z), 20), high: size.y }, aspect),
    );
  }

  private listenForClicks(stage: Stage): void {
    stage.onPress((press) => {
      const shown = this.content.children.filter(
        (o) => o.visible && (o.userData['building'] || o.userData['conveyors']),
      );
      const hit = press
        .hits(shown)
        .find(
          (h) =>
            !h.object.userData['conveyors'] ||
            this.clips.every((plane) => plane.distanceToPoint(h.point) >= 0),
        );
      const building: AreaBuilding | null = hit?.object.userData['building'] ?? null;
      const conveyors: MapConveyor[] | undefined = hit?.object.userData['conveyors'];
      this.selected.set(building);
      this.selectedConveyor.set(
        conveyors && hit?.faceIndex != null
          ? conveyors[pieceAt(hit.object.userData['starts'], hit.faceIndex)]
          : null,
      );
      if ((building || this.selectedConveyor()) && this.sidebar.current()?.key !== 'pipe-design')
        this.sidebar.show('info');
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
      this.draft.box(inBox(this.machinesOnScreen(stage), box), mode);
    };
    element.addEventListener('pointerup', letGo);
    element.addEventListener('pointercancel', letGo);
  }

  private seenRange(stage: HTMLElement): SeenRange {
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
    };
  }

  private machinesOnScreen(stage: Stage): (ScreenPoint & { id: string })[] {
    return this.content.children
      .filter((o) => {
        const building: AreaBuilding | undefined = o.userData['building'];
        return o.visible && choosableAsFactoryMachine(building);
      })
      .flatMap((o) => {
        if (!(o instanceof THREE.Mesh)) return [];
        const geometry = o.geometry;
        if (!geometry.boundingBox) geometry.computeBoundingBox();
        const at = stage.onScreen(geometry.boundingBox!.getCenter(new THREE.Vector3()));
        const building: AreaBuilding = o.userData['building'];
        return at ? [{ id: building.id, ...at }] : [];
      });
  }

  private readonly highlightMaterial = new THREE.MeshLambertMaterial({
    color: '#ffffff',
    emissive: '#ffd54f',
    emissiveIntensity: 0.6,
    side: THREE.DoubleSide,
  });
  private readonly highlightTubeMaterial = new THREE.MeshLambertMaterial({
    color: '#ffffff',
    emissive: '#ffd54f',
    emissiveIntensity: 0.6,
    side: THREE.DoubleSide,
    clippingPlanes: this.clips,
  });
  private readonly chosenMaterial = new THREE.MeshLambertMaterial({
    color: '#42a5f5',
    emissive: '#1565c0',
    emissiveIntensity: 0.5,
    side: THREE.DoubleSide,
  });
  private readonly ownedMaterial = new THREE.MeshLambertMaterial({
    color: '#26a69a',
    emissive: '#00695c',
    emissiveIntensity: 0.5,
    side: THREE.DoubleSide,
    clippingPlanes: this.clips,
  });
  private readonly outputMarker = new THREE.MeshLambertMaterial({
    color: '#66bb6a',
    emissive: '#2e7d32',
    emissiveIntensity: 0.6,
    clippingPlanes: this.clips,
  });
  private readonly inputMarker = new THREE.MeshLambertMaterial({
    color: '#ffa726',
    emissive: '#e65100',
    emissiveIntensity: 0.6,
    clippingPlanes: this.clips,
  });
  private readonly markerGeometry = new THREE.SphereGeometry(1.2, 12, 8);

  private paint(
    selectedId: string | null,
    chosen: ReadonlySet<string>,
    owned: ReadonlySet<string>,
  ): void {
    for (const object of this.content.children) {
      const building: AreaBuilding | undefined = object.userData['building'];
      if (!building || !(object instanceof THREE.Mesh)) continue;
      object.material =
        building.id === selectedId
          ? this.highlightMaterial
          : chosen.has(building.id)
            ? this.chosenMaterial
            : owned.has(building.id)
              ? this.ownedMaterial
              : object.userData['material'];
    }
  }
}
