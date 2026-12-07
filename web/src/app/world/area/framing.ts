import { CurvePointDocument } from '../../api/models/curve-point-document';
import { Position } from '../../shared/display';
import { Area, inArea, sampleCurve3d } from './area-model';

export function framingDistance(size: { across: number; high: number }, aspect: number): number {
  return Math.max(size.high, size.across / Math.min(1, aspect)) * 1.3;
}

export function pointsToFrame(curves: CurvePointDocument[][], area: Area): Position[] {
  return curves.flatMap((curve) => sampleCurve3d(curve).filter((point) => inArea(point, area)));
}
