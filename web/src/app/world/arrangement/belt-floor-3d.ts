import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { ArrangedMachineResponse } from '../../api/models/arranged-machine-response';
import { ArrangementMachinesResponse } from '../../api/models/arrangement-machines-response';
import { ArrangementResponse } from '../../api/models/arrangement-response';
import { WorldPoint } from '../../api/models/world-point';
import { Position } from '../../shared/display';
import { buildingBoxes } from '../area/area-model';
import { boxGeometry } from '../area/box-geometry';
import { disposeGeometry, Stage } from '../stage/stage';
import { CatalogNames } from '../../shared/catalog-names';
import { BeltFloor, beltFloor, BeltMark, Shown } from './belt-floor';
import {
  beltStretches3d,
  floorDistance,
  placedMachines,
  SourceKind,
  spotNames,
  wayHeight,
} from './arrangement-model';

interface MarkOf {
  key: string;
  level?: number;
}

const beltWidthMetres = 1.2;
const beltThicknessMetres = 0.25;
const pipeRadiusMetres = 0.7;

@Component({
  selector: 'app-belt-floor-3d',
  template: `
    <div #stage class="stage">
      @if (tip(); as tip) {
        <div
          class="tip"
          [style.left.px]="tip.x"
          [style.top.px]="tip.y"
          [innerHTML]="tip.html"
        ></div>
      }
    </div>
  `,
  styles: `
    :host {
      display: block;
      height: 100%;
    }
    .stage {
      position: relative;
      height: 100%;
      border-radius: 4px;
      overflow: hidden;
      background: var(--scene, #1b1f24);
    }
    .tip {
      position: absolute;
      transform: translate(12px, 12px);
      pointer-events: none;
      padding: 4px 8px;
      border-radius: 4px;
      background: #fff;
      color: #222;
      font-size: 12px;
      white-space: nowrap;
      box-shadow: 0 1px 3px rgba(0, 0, 0, 0.4);
    }
  `,
})
export class BeltFloor3d {
  readonly arrangement = input.required<ArrangementResponse>();

  readonly colourOf = input.required<(factoryId: string) => string | undefined>();

  readonly ownerOf = input<(machine: string) => { name: string; colour: string } | undefined>(
    () => undefined,
  );

  readonly levels = input<ReadonlySet<number> | null>(null);

  readonly machines = input<ArrangementMachinesResponse | null>(null);

  readonly showMachines = input(true);

  readonly focused = input<ReadonlySet<string>>(new Set());

  readonly picked = output<string>();

  protected readonly tip = signal<{ html: string; x: number; y: number } | null>(null);

  private readonly names = inject(CatalogNames);
  private readonly element = viewChild.required<ElementRef<HTMLElement>>('stage');
  private stage?: Stage;
  private readonly content = new THREE.Group();
  private drawn: ArrangementResponse | null = null;
  private arrowsOf: THREE.Object3D | null = null;
  private readonly materials = new Map<string, THREE.Material>();

  constructor() {
    afterNextRender(() => this.start());
    inject(DestroyRef).onDestroy(() => this.stop());
    effect(() => {
      const arrangement = this.arrangement();
      const machines = this.machines();
      this.colourOf();
      this.ownerOf();
      if (this.stage) this.draw(arrangement, machines);
    });
    effect(() => {
      const [levels, machines, focused] = [this.levels(), this.showMachines(), this.focused()];
      if (this.stage) this.show(levels, machines, focused);
    });
  }

  private start(): void {
    const stage = new Stage(this.element().nativeElement, { far: 50000 });
    this.stage = stage;
    const sun = new THREE.DirectionalLight('#ffffff', 1.6);
    sun.position.set(0.4, 1, 0.3);
    stage.scene.add(this.content, new THREE.AmbientLight('#ffffff', 1.2), sun);
    const canvas = stage.canvas;
    canvas.addEventListener('pointermove', (event) => this.point(event));
    canvas.addEventListener('pointerleave', (event) => {
      if (event.pointerType === 'mouse') this.tip.set(null);
    });
    stage.onPress((press) => {
      const hits = press.hits(this.content.children).filter((hit) => hit.object.visible);
      this.pick(hits);
      this.toggleArrows(stage, hits);
      if (press.pointerType !== 'mouse') this.tipAt(press, hits);
    });
    this.draw(this.arrangement(), this.machines());
  }

  private stop(): void {
    this.stage?.dispose();
    this.clear();
    this.materials.forEach((material) => material.dispose());
  }

  private clear(): void {
    this.content.traverse((object) => {
      disposeGeometry(object);
      const faded: THREE.Material | undefined = object.userData['faded'];
      faded?.dispose();
    });
    this.content.clear();
  }

  private marksFor(
    arrangement: ArrangementResponse,
    focused: ReadonlySet<string>,
    levels: ReadonlySet<number> | null,
  ): BeltFloor {
    return untracked(() =>
      beltFloor({
        arrangement,
        colourOf: this.colourOf(),
        names: spotNames(this.names, this.ownerOf()),
        focused,
        levels,
      }),
    );
  }

  private draw(
    arrangement: ArrangementResponse,
    machines: ArrangementMachinesResponse | null,
  ): void {
    this.clear();
    this.clearArrows();
    this.drawn = arrangement;
    const marks = this.marksFor(arrangement, untracked(this.focused), untracked(this.levels));
    const arranged = new Set(arrangement.factories.map((factory) => factory.factoryId));
    const { area, ceilingMetres } = arrangement.summary;
    const corners = arrangement.belts.flatMap((belt) => belt.corners);
    const bounds = area ?? {
      x0: Math.min(...corners.map((c) => c.x)),
      y0: Math.min(...corners.map((c) => c.y)),
      x1: Math.max(...corners.map((c) => c.x)),
      y1: Math.max(...corners.map((c) => c.y)),
    };
    const middle = { x: (bounds.x0 + bounds.x1) / 2, y: (bounds.y0 + bounds.y1) / 2 };

    const [width, depth] = [(bounds.x1 - bounds.x0) / 100, (bounds.y1 - bounds.y0) / 100];
    const floorMaterial = this.material('#3a4048', 0.5);
    floorMaterial.depthWrite = false;
    const floor = new THREE.Mesh(new THREE.BoxGeometry(width, 0.5, depth), floorMaterial);
    floor.position.set(0, -0.75, 0);
    this.content.add(floor);

    marks.factories.forEach(({ key, factoryId, plot, colour, tooltip }) => {
      const slab = new THREE.Mesh(
        new THREE.BoxGeometry((plot.x1 - plot.x0) / 100, 1, (plot.y1 - plot.y0) / 100),
        this.material(colour, 0.35),
      );
      slab.userData['tooltip'] = tooltip;
      slab.position.set(
        ((plot.x0 + plot.x1) / 2 - middle.x) / 100,
        ceilingMetres + 0.5,
        ((plot.y0 + plot.y1) / 2 - middle.y) / 100,
      );
      slab.userData['factory'] = factoryId;
      this.shows(slab, { key });
      this.content.add(slab);
    });

    const footprints = new Map(
      (machines?.footprints ?? []).map((footprint) => [footprint.id, footprint]),
    );
    const owned = new Map<string, ArrangedMachineResponse[]>();
    for (const machine of machines?.machines ?? [])
      owned.set(machine.factoryId, [...(owned.get(machine.factoryId) ?? []), machine]);
    marks.factories.forEach(({ key, factoryId, plot, colour, tooltip }) => {
      const standing = owned.get(factoryId) ?? [];
      if (standing.length === 0) return;
      const lowest = Math.min(...standing.map((machine) => machine.position.z));
      const at = (p: Position) =>
        new THREE.Vector3(
          (p.x - middle.x) / 100,
          ceilingMetres + 1 + (p.z - lowest) / 100,
          (p.y - middle.y) / 100,
        );
      const geometries = placedMachines(standing, footprints, plot).flatMap((machine) =>
        buildingBoxes(machine, footprints).map((box) => boxGeometry(box, at)),
      );
      const mesh = new THREE.Mesh(mergeGeometries(geometries), this.material(colour));
      geometries.forEach((geometry) => geometry.dispose());
      mesh.userData['tooltip'] = tooltip;
      mesh.userData['machines'] = true;
      mesh.userData['factory'] = factoryId;
      this.shows(mesh, { key });
      this.content.add(mesh);
    });

    marks.ways.forEach((way) => {
      const line = new THREE.Line(
        new THREE.BufferGeometry().setFromPoints(
          [...way.points, ...way.links.flatMap((link) => [...[...link].reverse(), ...link])].map(
            (point) =>
              new THREE.Vector3(
                (point.x - middle.x) / 100,
                wayHeight(point, way.entry),
                (point.y - middle.y) / 100,
              ),
          ),
        ),
        new THREE.LineBasicMaterial({ color: way.colour }),
      );
      line.userData['tooltip'] = way.tooltip;
      line.userData['pointedBeforeFactories'] = true;
      this.shows(line, { key: way.key });
      this.content.add(line);

      if (way.spot) {
        const drum = this.mark(way.spot, middle);
        drum.position.y += wayHeight(way.points[0] ?? way.entry, way.entry);
        this.shows(drum, { key: way.key });
        this.content.add(drum);
      }
    });

    marks.joints.forEach((joint) => {
      const cube = new THREE.Mesh(
        new THREE.BoxGeometry(2.5, 2, 2.5),
        new THREE.MeshBasicMaterial({ color: joint.colour }),
      );
      cube.position.set(
        (joint.at.x - middle.x) / 100,
        joint.height === null ? ceilingMetres - 1 : joint.height + 0.5,
        (joint.at.y - middle.y) / 100,
      );
      cube.userData['tooltip'] = joint.tooltip;
      cube.userData['pointedBeforeFactories'] = true;
      cube.userData['arrows'] = joint.arrows.map((arrow) => ({
        ...arrow,
        at: new THREE.Vector3(
          (arrow.at.x - middle.x) / 100,
          cube.position.y,
          (arrow.at.y - middle.y) / 100,
        ),
      }));
      this.shows(cube, { key: joint.key });
      this.content.add(cube);
    });

    marks.crossings.forEach((crossing) => {
      const ball = new THREE.Mesh(
        new THREE.SphereGeometry(1.2, 12, 8),
        new THREE.MeshBasicMaterial({ color: '#ffb300' }),
      );
      ball.position.set(
        (crossing.at.x - middle.x) / 100,
        crossing.height + 1,
        (crossing.at.y - middle.y) / 100,
      );
      ball.userData['tooltip'] = crossing.tooltip;
      ball.userData['pointedBeforeFactories'] = true;
      this.shows(ball, { key: crossing.key });
      this.content.add(ball);
    });

    marks.belts.forEach(({ spot }) => {
      if (!spot) return;
      const drum = this.mark(spot, middle);
      this.shows(drum, { key: spot.key });
      this.content.add(drum);
    });

    marks.belts.forEach(({ key, belt, colour, tooltip }) => {
      const stretches = beltStretches3d(belt, middle, ceilingMetres, arranged);
      const byLevel = new Map<number, THREE.BufferGeometry[]>();
      stretches.forEach(({ from, to, level }, j) => {
        const geometries = byLevel.get(level) ?? [];
        byLevel.set(level, geometries);
        const piece = this.stretch(new THREE.Vector3(...from), new THREE.Vector3(...to), belt.pipe);
        if (piece) geometries.push(piece);
        if (j < stretches.length - 1)
          geometries.push(this.joint(new THREE.Vector3(...to), belt.pipe));
      });
      const opacity = belt.pipe ? 0.75 : 1;
      for (const [level, geometries] of byLevel) {
        if (geometries.length === 0) continue;
        const mesh = new THREE.Mesh(mergeGeometries(geometries), this.material(colour, opacity));
        geometries.forEach((geometry) => geometry.dispose());
        mesh.userData['tooltip'] = tooltip;
        mesh.userData['pointedBeforeFactories'] = true;
        this.shows(mesh, { key, level });
        this.content.add(mesh);
      }
    });

    this.frame();
    this.show(untracked(this.levels), untracked(this.showMachines), untracked(this.focused));
  }

  private show(
    levels: ReadonlySet<number> | null,
    machines: boolean,
    focused: ReadonlySet<string>,
  ): void {
    if (!this.drawn) return;
    const byKey = marksByKey(this.marksFor(this.drawn, focused, levels));
    for (const object of this.content.children) {
      const {
        mark,
        full,
        faded,
      }: { mark?: MarkOf; full?: THREE.Material; faded?: THREE.Material } = object.userData;
      const found = mark && byKey.get(mark.key);
      if (!mark || !found) continue;
      const shown: Shown =
        mark.level !== undefined && 'fadedOn' in found
          ? { hidden: found.hidden, faded: found.fadedOn(mark.level) }
          : found;
      object.visible = !shown.hidden && (machines || !object.userData['machines']);
      if (full && faded && (object instanceof THREE.Mesh || object instanceof THREE.Line))
        object.material = shown.faded ? faded : full;
    }
  }

  private shows(object: THREE.Mesh | THREE.Line, mark: MarkOf): void {
    object.userData['mark'] = mark;
    this.fadable(object);
  }

  private fadable(object: THREE.Mesh | THREE.Line): void {
    if (Array.isArray(object.material))
      throw new Error('A piece that fades is drawn with one material');
    const full = object.material;
    const faded = full.clone();
    faded.transparent = true;
    faded.opacity = full.opacity * 0.2;
    faded.depthWrite = false;
    Object.assign(object.userData, { full, faded });
  }

  private toggleArrows(stage: Stage, hits: readonly THREE.Intersection[]): void {
    const hit = hits.find((candidate) => candidate.object.userData['arrows']);
    const clicked = hit && hit.object !== this.arrowsOf ? hit.object : null;
    this.arrowsOf = clicked;
    stage.showArrows(clicked ? clicked.userData['arrows'] : []);
  }

  private clearArrows(): void {
    this.arrowsOf = null;
    this.stage?.showArrows([]);
  }

  private pick(hits: readonly THREE.Intersection[]): void {
    const hit = hits.find((candidate) => candidate.object.userData['factory']);
    if (hit) this.picked.emit(hit.object.userData['factory']);
  }

  private point(event: PointerEvent): void {
    if (event.buttons !== 0) {
      this.tip.set(null);
      return;
    }
    if (event.pointerType !== 'mouse' || !this.stage) return;
    const rect = this.stage.canvas.getBoundingClientRect();
    const hits = this.stage
      .hitsAt(event, this.content.children)
      .filter((hit) => hit.object.visible);
    this.tipAt({ x: event.clientX - rect.left, y: event.clientY - rect.top }, hits);
  }

  private tipAt(at: { x: number; y: number }, hits: readonly THREE.Intersection[]): void {
    const labelled = hits.filter((hit) => hit.object.userData['tooltip']);
    const hit =
      labelled.find((candidate) => candidate.object.userData['pointedBeforeFactories']) ??
      labelled[0];
    this.tip.set(hit ? { html: hit.object.userData['tooltip'], x: at.x, y: at.y } : null);
  }

  private mark(
    mark: { kind: SourceKind; at: WorldPoint; colour: string; tooltip: string },
    middle: { x: number; y: number },
  ): THREE.Mesh {
    const node = mark.kind === 'miner' || mark.kind === 'extractor';
    const shown = new THREE.Mesh(
      node ? new THREE.CylinderGeometry(2.5, 2.5, 1.5, 16) : new THREE.SphereGeometry(1.75, 16, 12),
      new THREE.MeshBasicMaterial({ color: mark.colour }),
    );
    shown.position.set(
      (mark.at.x - middle.x) / 100,
      node ? 0.75 : 1.75,
      (mark.at.y - middle.y) / 100,
    );
    shown.userData['tooltip'] = mark.tooltip;
    shown.userData['pointedBeforeFactories'] = true;
    return shown;
  }

  private stretch(
    from: THREE.Vector3,
    to: THREE.Vector3,
    pipe: boolean,
  ): THREE.BufferGeometry | null {
    const length = from.distanceTo(to);
    if (length === 0) return null;
    const geometry = pipe
      ? new THREE.CylinderGeometry(pipeRadiusMetres, pipeRadiusMetres, length, 8).rotateX(
          Math.PI / 2,
        )
      : new THREE.BoxGeometry(beltWidthMetres, beltThicknessMetres, length);
    const along = to.clone().sub(from).normalize();
    const turn = new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 0, 1), along);
    const middle = from.clone().add(to).multiplyScalar(0.5);
    return geometry.applyMatrix4(
      new THREE.Matrix4().compose(middle, turn, new THREE.Vector3(1, 1, 1)),
    );
  }

  private joint(at: THREE.Vector3, pipe: boolean): THREE.BufferGeometry {
    const geometry = pipe
      ? new THREE.SphereGeometry(pipeRadiusMetres, 8, 6)
      : new THREE.BoxGeometry(beltWidthMetres, beltThicknessMetres, beltWidthMetres);
    return geometry.translate(at.x, at.y, at.z);
  }

  private material(colour: string, opacity = 1): THREE.Material {
    const key = `${colour}/${opacity}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshLambertMaterial({
        color: colour,
        transparent: opacity < 1,
        opacity,
      });
      this.materials.set(key, material);
    }
    return material;
  }

  private frame(): void {
    this.stage?.frame(
      new THREE.Box3().setFromObject(this.content),
      new THREE.Vector3(1, 0.6, 1.15),
      (size, aspect) => floorDistance(Math.max(size.x, size.y, size.z, 20), aspect),
    );
  }
}

function marksByKey(marks: BeltFloor): ReadonlyMap<string, Shown | BeltMark> {
  const spots = marks.belts.flatMap(({ spot }) => (spot ? [spot] : []));
  return new Map(
    [
      ...marks.factories,
      ...marks.belts,
      ...spots,
      ...marks.ways,
      ...marks.joints,
      ...marks.crossings,
    ].map((mark): [string, Shown | BeltMark] => [mark.key, mark]),
  );
}
