import * as THREE from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

import { FootprintDocument } from '../../api/models/footprint-document';
import { MapConveyor } from '../../api/models/map-conveyor';
import { Position } from '../../shared/display';
import { DesignRiskResponse } from '../../api/models/design-risk-response';
import { pipeDesignLooks } from '../design-risks/design-risk-list';
import { disposeGeometry } from '../stage/stage';
import { buildingBoxes, riskInCentimetres } from './area-model';
import { boxGeometry, tubeGeometry } from './box-geometry';

export interface DesignRiskHighlight {
  colour: string;
  piece: THREE.BufferGeometry | null;
  at: THREE.Vector3;
  focused: boolean;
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
  const piece = (id: string): THREE.BufferGeometry | null => {
    const conveyor = conveyorById.get(id);
    if (conveyor && conveyor.curve.length >= 2) return tubeGeometry(conveyor, at, 0.25);
    const building = buildingById.get(id);
    if (!building) return null;
    return mergeGeometries(
      buildingBoxes(building, footprintById).map((box) => boxGeometry(box, at)),
    );
  };
  return parts.map((part) => ({
    colour: pipeDesignLooks[part.kind].colour,
    piece: piece(part.piece),
    at: at(riskInCentimetres(part)),
    focused: part === focused,
  }));
}

const DrawnLast = 10;

const FocusedDrawnLast = 11;

const MarkerAbovePiece = 4;

export class DesignRiskHighlights {
  readonly group = new THREE.Group();
  private readonly marker = new THREE.SphereGeometry(1.6, 16, 12);
  private readonly materials = new Map<string, THREE.MeshBasicMaterial>();
  private focused: THREE.Mesh[] = [];

  show(highlights: DesignRiskHighlight[]): void {
    this.clear();
    this.focused = [];
    for (const { colour, piece, at, focused } of highlights) {
      const material = this.material(focused ? brighter(colour) : colour);
      const meshes: THREE.Mesh[] = [new THREE.Mesh(this.marker, material)];
      meshes[0].position.copy(at).add(new THREE.Vector3(0, MarkerAbovePiece, 0));
      if (piece) meshes.push(new THREE.Mesh(piece, material));
      for (const mesh of meshes) this.group.add(this.drawnThrough(mesh, focused));
      if (focused) this.focused = meshes;
    }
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
    for (const child of this.group.children)
      if (child instanceof THREE.Mesh && child.geometry !== this.marker) disposeGeometry(child);
    this.group.clear();
  }

  private drawnThrough(mesh: THREE.Mesh, focused: boolean): THREE.Mesh {
    mesh.renderOrder = focused ? FocusedDrawnLast : DrawnLast;
    return mesh;
  }

  private material(colour: string): THREE.MeshBasicMaterial {
    let material = this.materials.get(colour);
    if (!material) {
      material = new THREE.MeshBasicMaterial({
        color: colour,
        side: THREE.DoubleSide,
        depthTest: false,
        depthWrite: false,
      });
      this.materials.set(colour, material);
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
