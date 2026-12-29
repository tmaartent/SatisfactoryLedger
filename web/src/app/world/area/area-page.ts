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
import { CatalogNames } from '../../shared/catalog-names';
import { megawatts, percent, perMinute, positionInMetres } from '../../shared/display';
import { problemMessage, whenAnalysed } from '../../shared/problem';
import { buildableText } from '../buildable-text';
import { contentEntries, Contents, statusLabels } from '../map/map-model';
import { MachineStatus, conveyorColours, statusColours } from '../piece-colour';
import { Area, areaAround, buildingBoxes, inArea, attachmentArrows } from './area-model';
import { ScreenPoint, Stage } from '../stage/stage';
import { PipeRisksTab } from '../design-risks/pipe-risks-tab';
import { RailDesignTab } from '../rails/rail-design-tab';
import { PathDesignTab } from '../vehicles/path-design-tab';
import { RiskDetails, ShownRisk } from '../risks/risk-details';
import { TrainRisksTab } from '../rails/train-risks-tab';
import { DesignRiskCount } from '../findings-summary';
import { SidebarTab } from '../../sidebar/sidebar-tab';
import { SidebarTabs } from '../../sidebar/sidebar-tabs';
import { framingDistance } from './framing';
import { ScreenBox, seenPart } from '../seen-part';
import { Explainer } from '../explain/explainer';
import { FactoryDeletion } from '../factory-deletion';
import { FactoryDraft, ownDraftOrThePages } from '../factory-draft';
import { factoriesInArea, OutlinedFactory } from './factory-outlines';
import { AreaBuilding, areaInTheScene, FocusedPartMinimumAcrossMetres } from './area-in-the-scene';
import { layersInTheScene } from './layers-in-the-scene';
import { pipeRisksInTheScene } from './pipe-risks-in-the-scene';
import { PressedRailPiece, railsInTheScene } from './rails-in-the-scene';
import { PressedVehiclePath, vehiclesInTheScene } from './vehicles-in-the-scene';
import { VehiclesTabKey } from '../vehicles/vehicle-choice';
import { VehiclePathInfo } from '../vehicles/vehicle-path-info';
import { VehiclesTab } from '../vehicles/vehicles-tab';
import { choiceFrom } from './see-in-3d';
import { choicesTop, choosableAsFactoryMachine, isTap, rectBetween, inBox } from './selection';
import { GameIcon } from '../../shared/game-icon';
import { loaded } from '../../shared/loaded';
import { toSignal } from '@angular/core/rxjs-interop';
import { PrototypeSwitcher } from '../../shared/prototype-switcher';
import { foundationsPrototype, foundationVariants, looks } from './foundations-prototype';

const factoryViewMarginCentimetres = 1500;
const onMore = (event: Event) => (event.target as Element).closest('.more') !== null;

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
    PipeRisksTab,
    RailDesignTab,
    PathDesignTab,
    RiskDetails,
    TrainRisksTab,
    SidebarTab,
    VehiclePathInfo,
    VehiclesTab,
    PrototypeSwitcher,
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
  protected readonly troubleColour = conveyorColours.trouble;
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

  protected readonly factories = resource({
    params: () => ({ id: this.id() }),
    loader: ({ params }) => this.api.invoke(traceFactories, params),
  });
  protected readonly factoriesShown = computed(() =>
    factoriesInArea(loaded(this.factories) ?? [], new Set(this.buildings().map((b) => b.id))),
  );

  private readonly riskTabOpen = computed(() =>
    ['pipe-design', 'rail-design', 'trains', 'path-design', 'vehicles', 'foundations'].includes(
      this.sidebar.current()?.key ?? '',
    ),
  );

  private readonly says = computed(() =>
    buildableText(
      {
        analysis: loaded(this.analysis),
        truckStations: loaded(this.world)?.truckStations ?? [],
        factories: loaded(this.factories) ?? [],
      },
      this.names,
    ),
  );
  protected readonly selectedSays = computed(() => {
    const building = this.inTheScene.selected();
    return building ? this.says().building(building) : null;
  });
  protected readonly selectedConveyorSays = computed(() => {
    const conveyor = this.inTheScene.selectedConveyor();
    return conveyor ? this.says().conveyor(conveyor) : null;
  });
  protected readonly headLiftColour = conveyorColours.shortOfHeadLift;
  protected readonly clickedMachine = computed(() => {
    const building = this.inTheScene.selected();
    return choosableAsFactoryMachine(building) ? building : null;
  });

  protected readonly dragBox = signal<ScreenBox | null>(null);
  protected readonly boxing = signal(false);
  protected readonly drawnBox = signal<ScreenBox | null>(null);
  protected readonly choicesAt = signal(0);

  protected readonly percent = percent;
  protected readonly perMinute = perMinute;
  protected readonly megawatts = megawatts;
  protected readonly position = positionInMetres;

  private readonly element = viewChild.required<ElementRef<HTMLElement>>('stage');
  private readonly seen = seenPart(() => this.element().nativeElement);
  private stage?: Stage;
  protected readonly inTheScene = areaInTheScene({
    world: () => loaded(this.world),
    area: this.area,
    buildings: this.buildings,
    analysis: () => loaded(this.analysis),
    factories: () => loaded(this.factories),
    connected: this.connected,
    defining: this.draft.defining,
    chosen: this.draft.chosen,
    preview: () => loaded(this.draft.preview),
    frame: (box, minimumAcross) => this.stage && this.frameBox(this.stage, box, minimumAcross),
    besideBuildingsAndBelts: () => [this.rails.bounds(), this.vehicles.bounds()],
  });
  protected readonly pipeRisks = pipeRisksInTheScene({
    snapshot: () => ({ id: this.id() }),
    world: this.world,
    buildingName: (className) => this.names.building(className),
    area: this.area,
    buildings: this.buildings,
    openTab: () => this.sidebar.current()?.key,
    defining: this.draft.defining,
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
    clips: this.inTheScene.clips,
  });
  protected readonly vehicles = vehiclesInTheScene({
    snapshot: () => ({ id: this.id() }),
    shapes: () => loaded(this.world),
    area: this.area,
    factoryView: () => this.factory() !== undefined,
    openTab: () => this.sidebar.current()?.key,
    clips: this.inTheScene.clips,
    itemName: (item) => this.names.item(item),
    vehiclePressed: () => this.sidebar.show(VehiclesTabKey),
  });
  // PROTOTYPE #535
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);
  protected readonly variant = computed(() => this.query()?.get('variant') ?? 'D');
  protected readonly foundationVariants = foundationVariants;
  protected readonly looks = looks;
  protected readonly foundations = foundationsPrototype({
    variant: this.variant,
    id: () => this.id(),
    world: () => loaded(this.world),
    factories: () => loaded(this.factories),
    factory: () => this.factory(),
    connected: this.connected,
    area: this.area,
    cutOff: this.inTheScene.cutOff,
    areaClips: this.inTheScene.areaClips,
    show: (floors) => this.inTheScene.floorsShown.set(floors),
  });
  // The lift: pressing a floor shows only that one, its + adds the floors up to it and its − hides it.
  // A mouse can also drag across the floors; by touch a drag scrolls.
  private liftFrom: number | null = null;
  private liftList: HTMLElement | null = null;
  private liftY = 0;
  protected liftDown(event: PointerEvent): void {
    if (this.liftFrom !== null) return;
    const list = event.currentTarget as HTMLElement;
    const stop = this.stopAt(list, event.clientY);
    if (stop === null || event.pointerType === 'touch' || onMore(event)) return;
    this.liftFrom = stop;
    this.liftList = list;
    this.liftY = event.clientY;
    list.setPointerCapture(event.pointerId);
    this.liftPick();
    requestAnimationFrame(this.liftScroll);
  }
  protected liftMove(event: PointerEvent): void {
    if (this.liftFrom === null) return;
    this.liftY = event.clientY;
    this.liftPick();
  }
  protected liftUp(): void {
    this.liftFrom = this.liftList = null;
  }
  protected liftTap(event: MouseEvent, stop: number): void {
    if (onMore(event)) this.foundations.addOrHide(stop);
    else if ((event as PointerEvent).pointerType !== 'mouse') this.foundations.setRange(stop, stop);
  }
  private liftPick(): void {
    const stop = this.liftList && this.stopAt(this.liftList, this.liftY);
    if (this.liftFrom !== null && stop !== null) this.foundations.setRange(this.liftFrom, stop);
  }
  private readonly liftScroll = (): void => {
    const list = this.liftList;
    if (list === null || this.liftFrom === null) return;
    const { top, bottom } = list.getBoundingClientRect();
    const by = this.liftY < top + 24 ? -5 : this.liftY > bottom - 24 ? 5 : 0;
    const before = list.scrollTop;
    list.scrollTop += by;
    if (list.scrollTop !== before) this.liftPick();
    requestAnimationFrame(this.liftScroll);
  };
  private stopAt(list: HTMLElement, y: number): number | null {
    const { left, width, top, bottom } = list.getBoundingClientRect();
    const stop = document
      .elementFromPoint(left + width / 2, Math.min(bottom - 4, Math.max(top + 4, y)))
      ?.closest('[data-stop]')
      ?.getAttribute('data-stop');
    return stop == null ? null : Number(stop);
  }
  protected readonly layers = layersInTheScene<ShownRisk, PressedRailPiece | PressedVehiclePath>({
    layers: [this.pipeRisks.layer, this.rails.layer, this.vehicles.layer, this.vehicles.riskLayer, this.foundations.layer],
    area: this.inTheScene,
    defining: this.draft.defining,
    frame: (box) => this.stage && this.frameBox(this.stage, box, FocusedPartMinimumAcrossMetres),
    seen: this.seen,
    picked: () => {
      if (!this.riskTabOpen()) this.sidebar.show('info');
      const machine = this.clickedMachine();
      if (machine) this.draft.choose(machine.id);
    },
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
    effect(() => {
      const seen = this.seen();
      untracked(() => this.stage?.lookInto(seen));
    });
    const choice = choiceFrom(inject(ActivatedRoute).snapshot.queryParams);
    if (choice) {
      this.sidebar.show(choice.tab);
      if (choice.tab === 'pipe-design') this.pipeRisks.choose(choice);
      else if (choice.tab === 'info') this.inTheScene.select(choice.piece);
      else if (choice.tab === 'path-design' || choice.tab === 'vehicles')
        this.vehicles.choose(choice);
      else this.rails.choice.choose(choice);
    }
    this.sidebar.closeWhereItCovers();
    inject(DestroyRef).onDestroy(() => this.stop());

    effect(() => this.drawAttachmentArrows());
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

  protected sentence(words: string): string {
    return `${words.charAt(0).toUpperCase()}${words.slice(1)}.`;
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
    this.stage.scene.add(new THREE.HemisphereLight(0xffffff, 0x445566, 2.2), sun);
    this.layers.attach(this.stage);
    this.listenForBoxes(this.stage, element);
    this.stage.lookInto(this.seen());
    this.drawAttachmentArrows();
  }

  private stop(): void {
    this.stage?.dispose();
    this.inTheScene.dispose();
    this.layers.dispose();
  }

  private drawAttachmentArrows(): void {
    const building = this.inTheScene.selected();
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

  private frameBox(stage: Stage, box: THREE.Box3, minimumAcross: number): void {
    stage.frame(
      box,
      new THREE.Vector3(1, 0.75, 1.15),
      (size, aspect) =>
        framingDistance(
          { across: Math.max(Math.hypot(size.x, size.z), minimumAcross), high: size.y },
          aspect,
        ),
      untracked(this.seen),
    );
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
          this.choicesAt.set(choicesTop(box, this.seen()));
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
}
