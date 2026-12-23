import * as THREE from 'three';

import { MapTrack } from '../../api/models/map-track';
import { TrainStandingResponse } from '../../api/models/train-standing-response';
import { carColours, standingCars, sticksOutText } from '../rails/standing-train';
import { spanLine } from '../rails/track-span';
import { LayerMaterials } from './layer-materials';
import { curvePoints, ribbon } from './ribbon';

const CarWidth = 2.8;
const CarLift = 1.6;
const CarRenderOrder = 12;
const LabelLift = 7;
const LabelSize = { width: 24, height: 4 };

export function standingTrainInTheScene(
  tracks: readonly MapTrack[],
  standing: TrainStandingResponse,
  middle: { x: number; y: number },
  materials: LayerMaterials,
): THREE.Object3D[] {
  const byId = new Map(tracks.map((track) => [track.id, track]));
  const lineOf = (span: { track: string; from: number; to: number }) => {
    const track = byId.get(span.track);
    if (!track) return [];
    const line = curvePoints(track.curve, middle).map((point) => point.toArray());
    return spanLine(line, track.lengthMetres, span.from, span.to).map(
      ([x, y, z]) => new THREE.Vector3(x, y, z),
    );
  };
  const cars = standingCars(standing).flatMap(({ car, kind, span }) => {
    const line = lineOf(span);
    if (line.length < 2) return [];
    const mesh = new THREE.Mesh(
      ribbon(line, CarWidth, CarLift),
      materials.onTopIn(carColours[kind]),
    );
    return Object.assign(mesh, {
      name: 'standing-car',
      userData: { car, kind },
      renderOrder: CarRenderOrder,
    });
  });
  const rearmost = standing.tail.at(-1);
  const at = rearmost && lineOf(rearmost).at(0);
  if (!at) return cars;
  const label = textLabel(sticksOutText(standing));
  label.position.copy(at).add(new THREE.Vector3(0, LabelLift, 0));
  return [...cars, label];
}

function drawingContextOf(canvas: HTMLCanvasElement): CanvasRenderingContext2D | null {
  try {
    return canvas.getContext('2d');
  } catch {
    return null;
  }
}

function textLabel(text: string): THREE.Sprite {
  const canvas = document.createElement('canvas');
  Object.assign(canvas, { width: 512, height: 85 });
  const context = drawingContextOf(canvas);
  if (context) {
    context.fillStyle = 'rgba(33, 33, 33, 0.85)';
    context.fillRect(0, 0, canvas.width, canvas.height);
    Object.assign(context, {
      fillStyle: '#ffffff',
      font: '600 40px Roboto, sans-serif',
      textAlign: 'center',
      textBaseline: 'middle',
    });
    context.fillText(text, canvas.width / 2, canvas.height / 2);
  }
  const label = new THREE.Sprite(
    new THREE.SpriteMaterial({
      map: context ? new THREE.CanvasTexture(canvas) : null,
      depthTest: false,
    }),
  );
  Object.assign(label, {
    name: 'standing-train-label',
    userData: { text },
    renderOrder: CarRenderOrder,
  });
  label.scale.set(LabelSize.width, LabelSize.height, 1);
  return label;
}
