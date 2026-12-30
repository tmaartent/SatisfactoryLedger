import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { FootprintDocument } from '../../api/models/footprint-document';
import { MapConveyor } from '../../api/models/map-conveyor';
import { Position } from '../../shared/display';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { pipeRiskColours } from '../design-risks/pipe-design';
import { emptyGroup } from '../stage/stage';
import { buildingBoxes, riskInCentimetres } from './area-model';
import { Shown } from '../shown/what-is-shown';
import { boxGeometry, tubeGeometry } from './box-geometry';
import { Cuts } from './cuts';
import { HeightCut } from './height-cut';

export interface DesignRiskHighlight {
  colour: string;
  line: THREE.BufferGeometry | null;
  building: THREE.BufferGeometry | null;
  at: THREE.Vector3;
  focused: boolean;
  shownBy(lit: Shown): boolean;
}

export interface RiskPieces {
  conveyors: MapConveyor[];
  buildings: { id: string; className: string; position: Position; yaw: number }[];
  footprints: FootprintDocument[];
  at: (p: Position) => THREE.Vector3;
}

export function designRiskHighlights(
  parts: readonly DesignRiskResponse[],
  focused: DesignRiskResponse | null,
  { conveyors, buildings, footprints, at }: RiskPieces,
): DesignRiskHighlight[] {
  const conveyorById = new Map(conveyors.map((conveyor) => [conveyor.id, conveyor]));
  const buildingById = new Map(buildings.map((building) => [building.id, building]));
  const footprintById = new Map(
    footprints.map((footprint): [string, FootprintDocument] => [footprint.id, footprint]),
  );
  return parts.map((part) => {
    const position = riskInCentimetres(part);
    const conveyor = conveyorById.get(part.piece);
    const line = conveyor && conveyor.curve.length >= 2 ? conveyor : undefined;
    const building = line ? undefined : buildingById.get(part.piece);
    return {
      colour: pipeRiskColours[part.kind],
      line: line ? tubeGeometry(line, at, 0.25) : null,
      building: building
        ? mergeGeometries(buildingBoxes(building, footprintById).map((box) => boxGeometry(box, at)))
        : null,
      at: at(position),
      focused: part === focused,
      shownBy: (lit) => (building ? lit.building(building) : lit.at(position.z)),
    };
  });
}

const DrawnLast = 10;

const FocusedDrawnLast = 11;

const MarkerAbovePiece = 4;

export class DesignRiskHighlights {
  readonly group = new THREE.Group();
  private readonly marker = new THREE.SphereGeometry(1.6, 16, 12);
  private readonly materials = new Map<string, THREE.MeshBasicMaterial>();
  private focused: THREE.Mesh[] = [];
  private wholeOrAbsent: { mesh: THREE.Mesh; shownBy: DesignRiskHighlight['shownBy'] }[] = [];

  constructor(private readonly cuts: Pick<Cuts, 'lit'>) {}

  show(highlights: DesignRiskHighlight[], lit: Shown): void {
    this.clear();
    this.focused = [];
    this.wholeOrAbsent = [];
    for (const { colour, line, building, at, focused, shownBy } of highlights) {
      const drawnIn = focused ? brighter(colour) : colour;
      const material = this.material(drawnIn, null);
      const meshes: THREE.Mesh[] = [new THREE.Mesh(this.marker, material)];
      meshes[0].position.copy(at).add(new THREE.Vector3(0, MarkerAbovePiece, 0));
      if (building) meshes.push(new THREE.Mesh(building, material));
      this.wholeOrAbsent.push(...meshes.map((mesh) => ({ mesh, shownBy })));
      if (line) meshes.push(new THREE.Mesh(line, this.material(drawnIn, this.cuts.lit)));
      for (const mesh of meshes) this.group.add(this.drawnThrough(mesh, focused));
      if (focused) this.focused = meshes;
    }
    this.leaveOnly(lit);
  }

  leaveOnly(lit: Shown): void {
    for (const { mesh, shownBy } of this.wholeOrAbsent) mesh.visible = shownBy(lit);
  }

  focusedBounds(): THREE.Box3 | null {
    if (this.focused.length === 0) return null;
    const bounds = new THREE.Box3();
    for (const mesh of this.focused) bounds.expandByObject(mesh);
    return bounds;
  }

  dispose(): void {
    this.clear();
    this.marker.dispose();
    this.materials.forEach((material) => material.dispose());
  }

  private clear(): void {
    emptyGroup(this.group, this.marker);
  }

  private drawnThrough(mesh: THREE.Mesh, focused: boolean): THREE.Mesh {
    mesh.renderOrder = focused ? FocusedDrawnLast : DrawnLast;
    return mesh;
  }

  private material(colour: string, cut: HeightCut | null): THREE.MeshBasicMaterial {
    const key = `${colour}:${cut ? 'cut' : 'whole'}`;
    let material = this.materials.get(key);
    if (!material) {
      material = new THREE.MeshBasicMaterial({
        color: colour,
        side: THREE.DoubleSide,
        depthTest: false,
        depthWrite: false,
      });
      cut?.applyTo(material);
      this.materials.set(key, material);
    }
    return material;
  }
}

function brighter(colour: string): string {
  const halfwayToWhite = (at: number) =>
    Math.round((parseInt(colour.slice(at, at + 2), 16) + 255) / 2)
      .toString(16)
      .padStart(2, '0');
  return `#${halfwayToWhite(1)}${halfwayToWhite(3)}${halfwayToWhite(5)}`;
}
